using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The values of the flight, of the ki, of the battle camera and of the clouds, read from VS.EXE. The addresses were read
/// in the raw instructions of the file on 2026-12-23 (openspec/changes/add-battle-flight, task 1.1). The values are those
/// of the game: lengths in world units with y down, durations in steps, speeds per step, angles in 1/4096 of a turn.
/// </summary>
public sealed class BattleFlightConstants
{
    /// <summary>The fighters have the numbers 1 to 38; the row 0 of the tables is not used.</summary>
    public const int FighterCount = 38;

    // ApplyFighterCommandState @ 0x8004A638: one 16-bit value per fighter number.
    private const uint ForwardSpeedsAddress = 0x8008302C, BackSpeedsAddress = 0x8008307C;

    // SpendFighterKi @ 0x8004A108: 12 columns of one byte per fighter number.
    private const uint KiCostsAddress = 0x80083968;
    private const int KiCostColumnCount = 12;

    // InitSlotRecords @ 0x800594B4: health and ki of the first fighter, then the place of the first one of each team.
    private const uint StartGaugesAddress = 0x80083D72, PlayerStartAddress = 0x80083DBA, OpponentStartAddress = 0x80083DDE;

    // DrawStageTiledSpritesTask @ 0x80040F78: three 32-bit values per cloud, and two pictures.
    private const uint CloudPositionsAddress = 0x80082750, CloudGroupAddress = 0x80082720, WideCloudGroupAddress = 0x80082738;

    // The animation stream of the state "forward" puts its goal at this distance of the opponent (0x80102138, operation 1:
    // half a turn back, then the distance).
    private const uint ApproachAddress = 0x80102138;
    private static readonly byte[] Approach = Convert.FromHexString("010002000A04010D00000008");

    // The factors of the formulas below.
    private const int AuraCostFactor = 100, AuraCostDivisor = 28;

    /// <summary>The aura multiplies the speeds by this ratio.</summary>
    public const double AuraSpeedFactor = 15.0 / 10;

    /// <summary>The speed grows by one of these parts of its maximum for each step.</summary>
    public const int SpeedRampParts = 4;

    /// <summary>Camera distance for each unit between the fighters: horizontally, then vertically.</summary>
    public const double CombatDistancePerWidth = 3.0 / 2, CombatDistancePerHeight = (16 + 1.0 / 8) / 2 / 2;

    /// <summary>Lowering of the camera target for each unit between the fighters: horizontally, then vertically.</summary>
    public const double CombatDropPerWidth = 1.0 / 2 - 1.0 / 4 + 1.0 / 8, CombatDropPerHeight = (2 - 1.0 / 4 - 1.0 / 32) / 2;

    /// <summary>Lowering of the camera target for each unit missing to <see cref="CombatNearGap"/>.</summary>
    public const double CombatNearDropFactor = 1.0 / 4;

    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // SpendFighterKi @ 0x8004A108: the column of the aura.
        new ExeConstant(nameof(AuraCostColumn), 0x8004A368, 0x3403, "ori v1,zero,0x8"),
        // AddFighterKiCharge @ 0x8004A518.
        new ExeConstant(nameof(KiChargeStep), 0x8004A598, 0x2464, "addiu a0,v1,0x12c"),
        new ExeConstant(nameof(KiMaximum), 0x8004A61C, 0x3402, "ori v0,zero,0x3e80"),
        // DispatchFighterNeutralCommand @ 0x8004B0A4: under this ki, a counter; the state ends when it goes under zero.
        new ExeConstant(nameof(ExhaustionThreshold), 0x8004B0F0, 0x2843, "slti v1,v0,0x190"),
        new ExeConstant(nameof(ExhaustionCounter), 0x8004B12C, 0x3403, "ori v1,zero,0x3c"),
        new ExeConstant(nameof(ExhaustionEndKi), 0x8004CE80, 0x3402, "ori v0,zero,0x190"),
        // EnterFighterState1C @ 0x8004AA9C and UpdateFighterState1C @ 0x8004AD80.
        new ExeConstant(nameof(DashSteps), 0x8004ACE0, 0x3403, "ori v1,zero,0xf"),
        new ExeConstant(nameof(DashSpeed), 0x8004ACEC, 0x3403, "ori v1,zero,0x32"),
        new ExeConstant(nameof(DashUpAngle), 0x8004AECC, 0x2402, "addiu v0,zero,-0x400"),
        new ExeConstant(nameof(DashDownAngle), 0x8004AF24, 0x2402, "addiu v0,zero,-0x600"),
        new ExeConstant(nameof(DashLeftAngle), 0x8004AF68, 0x2483, "addiu v1,a0,-0x400"),
        // MatchRepeatedFaceButton @ 0x80048C20: the ages it searches are 0 to these limits minus one.
        new ExeConstant(nameof(DoubleTapBufferSteps), 0x80048CA8, 0x3404, "ori a0,zero,0x5"),
        new ExeConstant(nameof(DoubleTapGapLimit), 0x80048D50, 0x3404, "ori a0,zero,0x5"),
        // CreateFighterTask @ 0x800512CC, every mode but the large arena.
        new ExeConstant(nameof(ArenaMaxX), 0x80051460, 0x3403, "ori v1,zero,0x1e0"),
        new ExeConstant(nameof(ArenaMaxZ), 0x80051478, 0x3403, "ori v1,zero,0x1e0"),
        new ExeConstant(nameof(ArenaMinX), 0x80051484, 0x2403, "addiu v1,zero,-0x1e0"),
        new ExeConstant(nameof(ArenaTop), 0x80051490, 0x2403, "addiu v1,zero,-0x300"),
        new ExeConstant(nameof(ArenaMinZ), 0x8005149C, 0x2403, "addiu v1,zero,-0x1e0"),
        // SetFighterTint @ 0x80047740: with the aura, and without it.
        new ExeConstant(nameof(AuraTint), 0x80047794, 0x3405, "ori a1,zero,0xff"),
        new ExeConstant(nameof(PlainTint), 0x800477C0, 0x3405, "ori a1,zero,0x80"),
        // RunBattleCameraTask @ 0x80027670: from START to the fight. The height of the target goes down.
        new ExeConstant(nameof(IntroSteps), 0x80027938, 0x3403, "ori v1,zero,0x50"),
        new ExeConstant(nameof(IntroHoldSteps), 0x8002797C, 0x2842, "slti v0,v0,0x11"),
        new ExeConstant(nameof(IntroHeightStep), 0x800279B4, 0x2442, "addiu v0,v0,-0x9"),
        new ExeConstant(nameof(IntroHeightEnd), 0x800279DC, 0x2402, "addiu v0,zero,-0xc0"),
        new ExeConstant(nameof(IntroPitchStep), 0x800279E4, 0x2482, "addiu v0,a0,-0x1"),
        new ExeConstant(nameof(IntroPitchEnd), 0x800279FC, 0x3402, "ori v0,zero,0xd0"),
        new ExeConstant(nameof(IntroDistanceStep), 0x80027A04, 0x2462, "addiu v0,v1,-0x4"),
        new ExeConstant(nameof(IntroYawEndOffset), 0x80027A1C, 0x2442, "addiu v0,v0,-0x7f0"),
        new ExeConstant(nameof(IntroYawEndLimit), 0x80027A20, 0x2C42, "sltiu v0,v0,0x21"),
        new ExeConstant(nameof(IntroYawStep), 0x80027A28, 0x2482, "addiu v0,a0,0x20"),
        // The same task, during the fight.
        new ExeConstant(nameof(CombatDistanceBias), 0x80027EC0, 0x3402, "ori v0,zero,0x200"),
        new ExeConstant(nameof(CombatPitch), 0x80027EC8, 0x3402, "ori v0,zero,0xc0"),
        new ExeConstant(nameof(CombatDistanceBase), 0x80028988, 0x2442, "addiu v0,v0,0x240"),
        new ExeConstant(nameof(CombatDistanceLimit), 0x800289B4, 0x3402, "ori v0,zero,0x1c00"),
        new ExeConstant(nameof(CombatNearGap), 0x80028A5C, 0x3402, "ori v0,zero,0x100"),
        // DrawStageTiledSpritesTask @ 0x80040F78. The target is y down here too: a positive one is above the ground.
        new ExeConstant(nameof(CloudScaleBias), 0x80040F9C, 0x3415, "ori s5,zero,0x4000"),
        new ExeConstant(nameof(CloudHiddenRange), 0x80041090, 0x2C82, "sltiu v0,a0,0x3e8"),
        new ExeConstant(nameof(CloudHeightWord), 0x800410CC, 0x3402, "ori v0,zero,0xfe0c"),
        new ExeConstant(nameof(WideCloudArena), 0x800410D4, 0x3402, "ori v0,zero,0x2"),
        new ExeConstant(nameof(OtherWideCloudArena), 0x800410E0, 0x3402, "ori v0,zero,0x6"),
        new ExeConstant(nameof(CloudCount), 0x80041180, 0x2E82, "sltiu v0,s4,0x50"),
    };

    public static readonly IReadOnlyList<ExeFormula> Formulas = new[]
    {
        // Cost of the table x 100: ((n x 3) x 8 + n) x 4.
        new ExeFormula("AuraCostFactor", 0x8004A34C, 0x00041840, 0x00621821, 0x000320C0, 0x00822021, 0x00041080),
        // / 28, only for the aura.
        new ExeFormula("AuraCostDivisor", 0x8004A374, 0x8FC20008, 0x3C049249, 0x34842493, 0x00440018, 0x00001810, 0x00622021, 0x00041903),
        // x 15 / 10.
        new ExeFormula("AuraSpeedFactor", 0x8004A7B4, 0x00041100, 0x00431023, 0x3C046666, 0x34846667, 0x00440018, 0x00001810, 0x00032083),
        // A quarter of the maximum speed for each step.
        new ExeFormula("SpeedRamp", 0x8004A7E8, 0x04410002, 0x00000000, 0x24420003, 0x00021083),
        // 3 x H + 16 x (V / 2) + (V / 2) / 8 + the base, before the halving below. CombatDistanceBase is in the middle.
        new ExeFormula("CombatDistance", 0x8002897C, 0x00061840, 0x00661821, 0x00071100),
        new ExeFormula("CombatDistance", 0x8002898C, 0x04E10002, 0x00621821, 0x24E40007, 0x000410C3, 0x00621021),
        // H / 2 - H / 4 + H / 8 + 2 x (V / 2) - (V / 2) / 4 - (V / 2) / 32, downwards.
        new ExeFormula(
            "CombatTargetHeight", 0x800289DC, 0x000917C2, 0x00C21021, 0xA7850012, 0x04C10002, 0x00022043, 0x24C80003, 0x00C01821,
            0x00081083, 0x04610002, 0x00822023, 0x24630007, 0x00E03021, 0x000310C3, 0x00821021, 0x00071840, 0x04E10002, 0x00432021,
            0x24E60003, 0x00E01821, 0x00061083, 0x04610002, 0x00822023, 0x2463001F, 0x00031143, 0x00821023, 0x00A22821),
        // (CombatNearGap - gap) / 4, for a gap under CombatNearGap.
        new ExeFormula("CombatNearDrop", 0x80028A60, 0x00431023, 0x04410002, 0x00000000, 0x24420003, 0x00021083, 0x00A21021),
        // Mean of the wanted distance and of the bias.
        new ExeFormula("CombatDistanceHalving", 0x80028D2C, 0x00021040, 0x00621021, 0x00021FC2, 0xAF820034, 0x00431021, 0x00021043),
        // The target covers half of its delay in one step.
        new ExeFormula("CombatTargetHalving", 0x80028DD8, 0x00021040, 0x00621821, 0xAF820038, 0x000317C2, 0xAF830038, 0x00621821, 0x00031843),
    };

    private readonly IReadOnlyDictionary<string, int> _values;

    private BattleFlightConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
    }

    public int AuraCostColumn => Value();
    public int KiChargeStep => Value();
    public int KiMaximum => Value();
    public int ExhaustionThreshold => Value();
    public int ExhaustionCounter => Value();
    public int ExhaustionEndKi => Value();
    public int DashSteps => Value();
    public int DashSpeed => Value();
    public int DashUpAngle => Value();
    public int DashDownAngle => Value();
    public int DashLeftAngle => Value();
    public int DoubleTapBufferSteps => Value();
    public int DoubleTapGapLimit => Value();
    public int ArenaMinX => Value();
    public int ArenaMaxX => Value();
    public int ArenaMinZ => Value();
    public int ArenaMaxZ => Value();
    public int ArenaTop => Value();
    public int AuraTint => Value();
    public int PlainTint => Value();
    public int IntroSteps => Value();
    public int IntroHoldSteps => Value();
    public int IntroHeightStep => Value();
    public int IntroHeightEnd => Value();
    public int IntroPitchStep => Value();
    public int IntroPitchEnd => Value();
    public int IntroDistanceStep => Value();
    public int IntroYawEndOffset => Value();
    public int IntroYawEndLimit => Value();
    public int IntroYawStep => Value();
    public int CombatPitch => Value();
    public int CombatDistanceBase => Value();
    public int CombatDistanceLimit => Value();
    public int CombatDistanceBias => Value();
    public int CombatNearGap => Value();
    public int CloudScaleBias => Value();
    public int CloudHiddenRange => Value();
    public int CloudHeightWord => Value();
    public int WideCloudArena => Value();
    public int OtherWideCloudArena => Value();
    public int CloudCount => Value();

    /// <summary>The values of the fighters 1 to 38, by number minus one.</summary>
    public IReadOnlyList<FighterFlight> Fighters { get; private init; } = [];

    /// <summary>The distance to the opponent where "forward" stops.</summary>
    public int ApproachDistance { get; private init; }

    public int StartHealth { get; private init; }
    public int StartKi { get; private init; }

    /// <summary>The place of the first fighter of each team, y down.</summary>
    public GamePoint PlayerStart { get; private init; }
    public GamePoint OpponentStart { get; private init; }

    /// <summary>The places of the clouds, y down, with the height the game draws them at.</summary>
    public IReadOnlyList<GamePoint> Clouds { get; private init; } = [];

    /// <summary>The part of the picture a cloud shows, in most arenas and in the two others.</summary>
    public SpriteGroupPart CloudGroup { get; private init; }
    public SpriteGroupPart WideCloudGroup { get; private init; }

    /// <summary>World units per pixel of a cloud.</summary>
    public float CloudUnitsPerPixel => (SpriteGroupPart.NoScale + CloudScaleBias) / (float)SpriteGroupPart.NoScale;

    /// <summary>The steps between two taps of a double tap, at most.</summary>
    public int DoubleTapSteps => DoubleTapGapLimit - 1;

    /// <summary>The steps without control: the counter ends under zero.</summary>
    public int ExhaustionSteps => ExhaustionCounter + 1;

    /// <summary>The yaw the camera turns to after START: the middle of the accepted range.</summary>
    public int CombatYaw => -IntroYawEndOffset + (IntroYawEndLimit - 1) / 2;

    /// <summary>The cloud picture of an arena.</summary>
    /// <param name="arena">The number of the arena, from 1; the game counts from 0.</param>
    public SpriteGroupPart CloudGroupOf(int arena) => arena - 1 == WideCloudArena || arena - 1 == OtherWideCloudArena ? WideCloudGroup : CloudGroup;

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not the expected executable; the message names the value and its
    /// address.</exception>
    public static BattleFlightConstants Read(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        IReadOnlyDictionary<string, int> values = executable.ReadConstants(Table);
        executable.CheckFormulas(Formulas);
        CheckValues(vsExePath, values);

        short[] gauges = ReadShorts(executable, nameof(StartHealth), StartGaugesAddress, 2);
        return new BattleFlightConstants(values)
        {
            Fighters = ReadFighters(vsExePath, executable, values[nameof(AuraCostColumn)]),
            ApproachDistance = ReadApproachDistance(vsExePath, executable),
            StartHealth = gauges[0],
            StartKi = gauges[1],
            PlayerStart = ReadStart(executable, nameof(PlayerStart), PlayerStartAddress),
            OpponentStart = ReadStart(executable, nameof(OpponentStart), OpponentStartAddress),
            Clouds = ReadClouds(executable, values[nameof(CloudCount)], (short)values[nameof(CloudHeightWord)]),
            CloudGroup = ReadCloudGroup(vsExePath, executable, nameof(CloudGroup), CloudGroupAddress),
            WideCloudGroup = ReadCloudGroup(vsExePath, executable, nameof(WideCloudGroup), WideCloudGroupAddress),
        };
    }

    private static FighterFlight[] ReadFighters(string vsExePath, PsxExecutable executable, int auraColumn)
    {
        short[] forward = ReadShorts(executable, "ForwardSpeeds", ForwardSpeedsAddress, FighterCount + 1);
        short[] back = ReadShorts(executable, "BackSpeeds", BackSpeedsAddress, FighterCount + 1);
        ReadOnlySpan<byte> costs = executable.ReadBytes("KiCosts", KiCostsAddress, (FighterCount + 1) * KiCostColumnCount);
        var fighters = new FighterFlight[FighterCount];
        for (int i = 0; i < fighters.Length; i++)
        {
            int number = i + 1;
            int cost = costs[number * KiCostColumnCount + auraColumn] * AuraCostFactor / AuraCostDivisor;
            if (forward[number] <= 0 || back[number] <= 0 || cost <= 0)
                throw new InvalidDataException(
                    $"'{vsExePath}': fighter {number} has the speeds {forward[number]} (0x{ForwardSpeedsAddress + number * sizeof(short):X8}) and " +
                    $"{back[number]} (0x{BackSpeedsAddress + number * sizeof(short):X8}), and the aura cost {cost} (0x{KiCostsAddress + number * KiCostColumnCount + auraColumn:X8}).");
            fighters[i] = new FighterFlight(number, forward[number], back[number], cost);
        }

        return fighters;
    }

    private static int ReadApproachDistance(string vsExePath, PsxExecutable executable)
    {
        ReadOnlySpan<byte> bytes = executable.ReadBytes(nameof(ApproachDistance), ApproachAddress, Approach.Length + sizeof(short));
        int difference = bytes.CommonPrefixLength(Approach);
        if (difference < Approach.Length)
            throw new InvalidDataException(
                $"'{vsExePath}': '{nameof(ApproachDistance)}' at 0x{ApproachAddress + difference:X8} holds 0x{bytes[difference]:X2}, expected 0x{Approach[difference]:X2}.");
        return BinaryPrimitives.ReadInt16LittleEndian(bytes[Approach.Length..]);
    }

    private static GamePoint ReadStart(PsxExecutable executable, string name, uint address)
    {
        short[] values = ReadShorts(executable, name, address, 3);
        return new GamePoint(values[0], values[1], values[2]);
    }

    /// <summary>The camera pivot moves the clouds in the large arena only; elsewhere the game adds this offset.</summary>
    private static GamePoint[] ReadClouds(PsxExecutable executable, int count, int heightOffset)
    {
        uint[] words = executable.ReadWords(nameof(Clouds), CloudPositionsAddress, count * 3);
        var clouds = new GamePoint[count];
        for (int i = 0; i < clouds.Length; i++)
            clouds[i] = new GamePoint((int)words[i * 3], (int)words[i * 3 + 1] + heightOffset, (int)words[i * 3 + 2]);
        return clouds;
    }

    private static SpriteGroupPart ReadCloudGroup(string vsExePath, PsxExecutable executable, string name, uint address)
    {
        SpriteGroupPart part = SpriteGroupPart.Read(executable.ReadBytes(name, address, SpriteGroupPart.ByteCount));
        if (!part.IsPlain)
            throw new InvalidDataException($"'{vsExePath}': '{name}' at 0x{address:X8} is not one plain part: {part}.");
        return part;
    }

    private static short[] ReadShorts(PsxExecutable executable, string name, uint address, int count)
    {
        ReadOnlySpan<byte> bytes = executable.ReadBytes(name, address, count * sizeof(short));
        var values = new short[count];
        for (int i = 0; i < count; i++)
            values[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes[(i * sizeof(short))..]);
        return values;
    }

    /// <summary>The instructions are checked by their upper half only: an impossible value would fail in the game.</summary>
    private static void CheckValues(string vsExePath, IReadOnlyDictionary<string, int> values)
    {
        string[] positive =
        [
            nameof(KiChargeStep), nameof(KiMaximum), nameof(ExhaustionThreshold), nameof(DashSteps), nameof(DashSpeed),
            nameof(DoubleTapBufferSteps), nameof(ArenaMaxX), nameof(ArenaMaxZ), nameof(PlainTint), nameof(IntroSteps),
            nameof(IntroYawStep), nameof(CombatDistanceBase), nameof(CombatDistanceLimit), nameof(CloudCount),
        ];
        foreach (string name in positive)
        {
            if (values[name] <= 0)
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {values[name]}, not a size.");
        }

        if (values[nameof(AuraCostColumn)] >= KiCostColumnCount)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(AuraCostColumn)}' is {values[nameof(AuraCostColumn)]}, not a column.");
        if (values[nameof(ArenaTop)] >= 0)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(ArenaTop)}' is {values[nameof(ArenaTop)]}, not above the ground.");
    }

    private int Value([CallerMemberName] string name = "") => _values[name];
}

/// <summary>The flight values of a fighter, for one step of the game.</summary>
public readonly record struct FighterFlight(int Number, int ForwardSpeed, int BackSpeed, int AuraCost);

/// <summary>A place in the game's axes: y down.</summary>
public readonly record struct GamePoint(int X, int Y, int Z);
