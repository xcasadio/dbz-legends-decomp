using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace DbzLegendsConverter;

/// <summary>
/// The values of the ki blasts and of the aura, read from VS.EXE. The addresses were read in the raw instructions of the
/// file on 2026-12-23 (openspec/changes/add-fighter-ki-attacks, task 1.1). The values are those of the game: lengths in world
/// units with y down, durations in steps, speeds per step, angles and scales in 1/4096.
/// </summary>
public sealed class KiAttackConstants
{
    /// <summary>1 in the scales, and one turn in the angles.</summary>
    public const int One = 0x1000;

    /// <summary>The colours of the aura.</summary>
    public const int AuraColorCount = 10;

    private const int FighterCount = BattleFlightConstants.FighterCount;

    // UpdateFighterState21 @ 0x8004BF50: one byte per fighter number.
    private const uint ShotsAddress = 0x800835CB;

    // SpendFighterKi @ 0x8004A108 and AddSlotGaugeContribution @ 0x8004E108: rows of one byte per attack.
    private const uint KiCostsAddress = 0x80083968, PowersAddress = 0x800835E4;
    private const int KiCostColumnCount = 12, PowerColumnCount = 16;

    // The start of a blast, 0x80042F74: three pairs of signed bytes per fighter number.
    private const uint HandOffsetsAddress = 0x80082C8A;
    private const int HandPairCount = 3;

    // The charge flame: two 32-bit scales per fighter, added to 1. The first row is the fighter 1.
    private const uint FlameScalesAddress = 0x80082ED4;

    // UpdateFighterAura @ 0x800340A8: heights every 4 bytes, scales every 16 bytes, colours every 2 bytes.
    private const uint MotionHeightsAddress = 0x800811C0, UprightHeightsAddress = 0x8008125C;
    private const uint MotionScalesAddress = 0x800812F8, UprightScalesAddress = 0x80081568, AuraColorsAddress = 0x800817D8;

    // The factors of the formulas below.
    private const int KiCostFactor = 100, KiCostDivisor = 8;

    /// <summary>A deflected blast turns by a random angle under this one, minus the start of the range.</summary>
    public const int DeflectionRange = 0xC00;

    /// <summary>An attack starts the aura pulse at a random speed under this one, plus the start of the range.</summary>
    public const int AttackPulseRange = 600;

    /// <summary>What the scale of the lying aura has too much for each step left before its steady size.</summary>
    public const int MotionAppearScale = 500;

    /// <summary>What its colour has too much for each step left.</summary>
    public const int MotionAppearColorStep = 0x20;

    /// <summary>What the scales win or lose for each step of the end of the aura.</summary>
    public const int FadeScale = 400, UprightFadeHeightScale = 200;

    /// <summary>The random part of the aim: none for a short charge, then small, then large.</summary>
    public const int SmallSpreadCharge = 10, LargeSpreadCharge = 20;
    public const int SmallSpread = 10, LargeSpread = 20, LargeSpreadHeight = 10;

    /// <summary>The spark of a light blow is drawn this much apart at random, along each axis.</summary>
    public const int HitSpread = 10;

    /// <summary>The sparks around a fighter that charges: at most this far along x and z, up to this height, one every two steps.</summary>
    public const int ChargeSparkSpread = 20, ChargeSparkHeight = 70, ChargeSparkSteps = 2;

    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // UpdateFighterState21 @ 0x8004BF50.
        new ExeConstant(nameof(ChargeLimit), 0x8004BFAC, 0x2843, "slti v1,v0,0x29"),
        new ExeConstant(nameof(ChargeSteps), 0x8004BFBC, 0x3403, "ori v1,zero,0x28"),
        new ExeConstant(nameof(MinimumShots), 0x8004C058, 0x3403, "ori v1,zero,0x1"),
        // SpendFighterKi and AddSlotGaugeContribution: the column of the blasts.
        new ExeConstant(nameof(KiCostColumn), 0x8004A3A0, 0x3403, "ori v1,zero,0x1"),
        new ExeConstant(nameof(PowerColumn), 0x8004E12C, 0x3402, "ori v0,zero,0x1"),
        new ExeConstant(nameof(BlastSpeed), 0x8004343C, 0x3402, "ori v0,zero,0x20"),
        new ExeConstant(nameof(EffectScaleBias), 0x800434E8, 0x3402, "ori v0,zero,0x200"),
        // SpawnFighterAfterimage @ 0x80026784.
        new ExeConstant(nameof(MaximumAfterimages), 0x80026794, 0x2842, "slti v0,v0,0x5"),
        new ExeConstant(nameof(AfterimageSteps), 0x80026820, 0x3402, "ori v0,zero,0x5"),
        new ExeConstant(nameof(DeflectionStart), 0x80042B14, 0x24A5, "addiu a1,a1,-0x600"),
        // The start of a blast: two ranges of the slope of the aim, and for each case a sequence and a pair of offsets.
        new ExeConstant(nameof(AimUpStart), 0x80042FA8, 0x2462, "addiu v0,v1,-0x800"),
        new ExeConstant(nameof(AimUpRange), 0x80042FAC, 0x2C42, "sltiu v0,v0,0x601"),
        new ExeConstant(nameof(AimDownStart), 0x80042FBC, 0x2462, "addiu v0,v1,-0x100"),
        new ExeConstant(nameof(AimDownRange), 0x80042FC0, 0x2C42, "sltiu v0,v0,0x701"),
        new ExeConstant(nameof(LevelSequence), 0x80042FB4, 0x3405, "ori a1,zero,0xa"),
        new ExeConstant(nameof(UpSequence), 0x80042FB8, 0x3405, "ori a1,zero,0xc"),
        new ExeConstant(nameof(DownSequence), 0x80042FCC, 0x3405, "ori a1,zero,0xb"),
        new ExeConstant(nameof(DownHandOffset), 0x800430CC, 0x3409, "ori t1,zero,0x4"),
        new ExeConstant(nameof(UpHandOffset), 0x800430D0, 0x3409, "ori t1,zero,0x2"),
        // UpdateFighterAura @ 0x800340A8.
        new ExeConstant(nameof(AuraRotation), 0x80034588, 0x2442, "addiu v0,v0,-0xa0"),
        new ExeConstant(nameof(MotionAppearSteps), 0x800342B0, 0x3402, "ori v0,zero,0x3"),
        new ExeConstant(nameof(TrailStartLength), 0x800342B8, 0x3402, "ori v0,zero,0xc8"),
        new ExeConstant(nameof(TrailGrowth), 0x800346B4, 0x2462, "addiu v0,v1,0x1f4"),
        new ExeConstant(nameof(FadeSteps), 0x800343F0, 0x3402, "ori v0,zero,0xa"),
        new ExeConstant(nameof(FadeColorStart), 0x800343E0, 0x3406, "ori a2,zero,0x80"),
        new ExeConstant(nameof(FadeColorStep), 0x800338AC, 0x2442, "addiu v0,v0,-0x10"),
        new ExeConstant(nameof(AttackPulseSpeedStart), 0x800341DC, 0x2442, "addiu v0,v0,0x2bc"),
        new ExeConstant(nameof(AttackPulseHeightSpeedStart), 0x8003424C, 0x2442, "addiu v0,v0,0x12c"),
        // The two forms, 0x800326AC and 0x80032C24.
        new ExeConstant(nameof(MotionAppearColorStart), 0x8003281C, 0x2442, "addiu v0,v0,0x40"),
        new ExeConstant(nameof(AuraColor), 0x80032A10, 0x3403, "ori v1,zero,0x60"),
        new ExeConstant(nameof(UprightAppearScale), 0x80032C30, 0x3402, "ori v0,zero,0x11f4"),
        new ExeConstant(nameof(UprightAppearSpeed), 0x80032C40, 0x3402, "ori v0,zero,0x3e8"),
        new ExeConstant(nameof(UprightAppearHeightSpeed), 0x80032C4C, 0x3402, "ori v0,zero,0x258"),
        new ExeConstant(nameof(PulseSlowdown), 0x80033380, 0x2442, "addiu v0,v0,-0x12c"),
        // The colours of the trail: on its axis, then on the edge of its blades.
        new ExeConstant(nameof(TrailFrontColor), 0x80034B50, 0x3402, "ori v0,zero,0xc0"),
        new ExeConstant(nameof(TrailMiddleColor), 0x80034B20, 0x3416, "ori s6,zero,0x60"),
        new ExeConstant(nameof(TrailFrontEdgeColor), 0x80034B94, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant(nameof(TrailMiddleEdgeColor), 0x80034B24, 0x3415, "ori s5,zero,0x20"),
        // The spark of a light blow, 0x8004D32C: the same distance along x and z, then the height.
        new ExeConstant(nameof(HitSpreadStart), 0x8004D3E0, 0x2462, "addiu v0,v1,-0x5"),
        new ExeConstant(nameof(HitHeight), 0x8004D42C, 0x2483, "addiu v1,a0,-0x1e"),
    };

    public static readonly IReadOnlyList<ExeFormula> Formulas = new[]
    {
        // Shots of the table x charge / 40.
        new ExeFormula("ShotCount", 0x8004C014, 0x00650018, 0x00001812, 0x3C056666, 0x34A56667, 0x00650018, 0x00002010, 0x00042903, 0x000327C3, 0x00A41823),
        // Cost of the table x 100 / 8.
        new ExeFormula("KiCostFactor", 0x8004A34C, 0x00041840, 0x00621821, 0x000320C0, 0x00822021, 0x00041080),
        new ExeFormula("KiCostDivisor", 0x8004A3B8, 0x04410002, 0x00000000, 0x24420007, 0x000210C3),
        // The rest of the division by 0xC00.
        new ExeFormula("DeflectionRange", 0x80042B18, 0x00002010, 0x00042243, 0x00832023, 0x00041840, 0x00641821, 0x00031A80, 0x00431023, 0x00A22821),
        // The rest of the division by 600.
        new ExeFormula(
            "AttackPulseRange", 0x800341A8, 0x3C101B4E, 0x361081B5, 0x00500018, 0x000227C3, 0x00001810, 0x00031983, 0x00641823, 0x00032080,
            0x00832021, 0x00041900, 0x00641823, 0x000318C0, 0x00431023),
        // The steps left x 500, then x 32 in the colour.
        new ExeFormula("MotionAppearScale", 0x80032744, 0x00031140, 0x00431023, 0x00021080, 0x00431021, 0x00021080),
        new ExeFormula("MotionAppearColor", 0x80032818, 0x00021140),
        // The steps done x 400, lying then standing, and x 200 for the height of the standing one.
        new ExeFormula("MotionFadeScale", 0x800337B8, 0x00031040, 0x00431021, 0x000210C0, 0x00431021, 0x00021100),
        new ExeFormula("UprightFadeScale", 0x80033B3C, 0x00031040, 0x00431021, 0x000210C0, 0x00431021, 0x00021100),
        new ExeFormula("UprightFadeHeightScale", 0x80033BB4, 0x00051040, 0x00451021, 0x000210C0, 0x00451021),
        new ExeFormula("UprightFadeHeightScale", 0x80033BD4, 0x000210C0, 0x00621823),
        // The remainder of a division by 10.
        new ExeFormula(
            "HitSpread", 0x8004D3A0, 0x3C056666, 0x34A56667, 0x00650018, 0x00002010, 0x00042883, 0x000337C3, 0x00A62023, 0x00803021,
            0x00062880, 0x00A42821, 0x00052040, 0x00641823),
    };

    /// <summary>Three blocks of the animation streams: the random part of the aim, the end of the flight of a blast, whose life
    /// is read in the last two bytes, and the sparks of the charge: their place, then the steps they appear at.</summary>
    private static readonly (string Name, uint Address, string Bytes)[] Blocks =
    [
        ("Spread", 0x80104D68,
            "030003000E05271B00000A000000384E10800000030003000E05271B000014000000144E10800000030003000E05271B00001E000000DC4D1080" +
            "000003000300060DEC140E00010003000300060DF60A0E02010003000300060DEC140E040100030003000E050000000000000000384E1080" +
            "000003000300060DEC140E00010003000300060DF60A0E02010003000300060DEC140E040100030003000E050000000000000000384E1080" +
            "000003000300060DF60A0E00010003000300060DF60A0E02010003000300060DF60A0E040100"),
        (nameof(BlastLifeSteps), BlastLifeAddress - 14, "020028000600030103030400FFFF"),
        ("ChargeSparks", 0x80102B84,
            "01001400060DEC140D000200" + "01001400060DBA000D040200" + "01001400060DEC140D080200" + "0100140006000D0E00000001" +
            "010001000A090000742C108001000000" + "030003000A090000802C108001000000" + "050005000A0900008C2C108001000000" +
            "070007000A090000982C108001000000" + "090009000A090000A42C108001000000" + "0B000B000A090000742C108001000000"),
    ];

    private const uint BlastLifeAddress = 0x80021AC4 + sizeof(ushort);

    private readonly IReadOnlyDictionary<string, int> _values;

    private KiAttackConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
    }

    public int ChargeLimit => Value();
    public int ChargeSteps => Value();
    public int MinimumShots => Value();
    public int KiCostColumn => Value();
    public int PowerColumn => Value();
    public int BlastSpeed => Value();
    public int EffectScaleBias => Value();
    public int DeflectionStart => Value();
    public int MaximumAfterimages => Value();
    public int AfterimageSteps => Value();
    public int AimUpStart => Value();
    public int AimUpRange => Value();
    public int AimDownStart => Value();
    public int AimDownRange => Value();
    public int LevelSequence => Value();
    public int UpSequence => Value();
    public int DownSequence => Value();
    public int DownHandOffset => Value();
    public int UpHandOffset => Value();
    public int AuraRotation => Value();
    public int MotionAppearSteps => Value();
    public int TrailStartLength => Value();
    public int TrailGrowth => Value();
    public int FadeSteps => Value();
    public int FadeColorStart => Value();
    public int FadeColorStep => Value();
    public int AttackPulseSpeedStart => Value();
    public int AttackPulseHeightSpeedStart => Value();
    public int MotionAppearColorStart => Value();
    public int AuraColor => Value();
    public int UprightAppearScale => Value();
    public int UprightAppearSpeed => Value();
    public int UprightAppearHeightSpeed => Value();
    public int PulseSlowdown => Value();
    public int TrailFrontColor => Value();
    public int TrailMiddleColor => Value();
    public int TrailFrontEdgeColor => Value();
    public int TrailMiddleEdgeColor => Value();
    public int HitSpreadStart => Value();
    public int HitHeight => Value();

    /// <summary>The values of the fighters 1 to 38, by number minus one.</summary>
    public IReadOnlyList<FighterKiAttack> Fighters { get; private init; } = [];

    /// <summary>The steps a blast flies.</summary>
    public int BlastLifeSteps { get; private init; }

    /// <summary>World units per pixel of an effect.</summary>
    public float EffectUnitsPerPixel => (One + EffectScaleBias) / (float)One;

    /// <summary>An aim lower than this slope uses the hand of the low shot. The angles go down from the horizon.</summary>
    public int AimDownSlope => -AimDownStart;

    /// <summary>An aim higher than this slope uses the hand of the high shot.</summary>
    public int AimUpSlope => One + AimUpStart - (AimUpRange - 1);

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not the expected executable; the message names the value and its
    /// address.</exception>
    public static KiAttackConstants Read(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        IReadOnlyDictionary<string, int> values = executable.ReadConstants(Table);
        executable.CheckFormulas(Formulas);
        foreach ((string name, uint address, string bytes) in Blocks)
            CheckBlock(vsExePath, executable, name, address, Convert.FromHexString(bytes));
        CheckValues(vsExePath, values);

        int life = BinaryPrimitives.ReadInt16LittleEndian(executable.ReadBytes(nameof(BlastLifeSteps), BlastLifeAddress, sizeof(short)));
        if (life <= 0)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(BlastLifeSteps)}' at 0x{BlastLifeAddress:X8} is {life}, not a duration.");

        return new KiAttackConstants(values) { Fighters = ReadFighters(vsExePath, executable, values), BlastLifeSteps = life };
    }

    private static FighterKiAttack[] ReadFighters(string vsExePath, PsxExecutable executable, IReadOnlyDictionary<string, int> values)
    {
        const int rows = FighterCount + 1;
        ReadOnlySpan<byte> shots = executable.ReadBytes("Shots", ShotsAddress, rows);
        ReadOnlySpan<byte> costs = executable.ReadBytes("KiCosts", KiCostsAddress, rows * KiCostColumnCount);
        ReadOnlySpan<byte> powers = executable.ReadBytes("Powers", PowersAddress, rows * PowerColumnCount);
        ReadOnlySpan<byte> hands = executable.ReadBytes("HandOffsets", HandOffsetsAddress, rows * HandPairCount * 2);
        uint[] flames = executable.ReadWords("FlameScales", FlameScalesAddress, FighterCount * 2);
        short[] motionHeights = executable.File.ReadInt16s(MotionHeightsAddress, rows * 2, "MotionHeights");
        short[] uprightHeights = executable.File.ReadInt16s(UprightHeightsAddress, rows * 2, "UprightHeights");
        uint[] motionScales = executable.ReadWords("MotionScales", MotionScalesAddress, rows * 4);
        uint[] uprightScales = executable.ReadWords("UprightScales", UprightScalesAddress, rows * 4);
        ReadOnlySpan<byte> colors = executable.ReadBytes("AuraColors", AuraColorsAddress, rows * 2);

        var fighters = new FighterKiAttack[FighterCount];
        for (int i = 0; i < fighters.Length; i++)
        {
            int number = i + 1;
            int kiPerShot = costs[number * KiCostColumnCount + values[nameof(KiCostColumn)]] * KiCostFactor / KiCostDivisor;
            int power = powers[number * PowerColumnCount + values[nameof(PowerColumn)]];
            // The high four bits; the low ones are not used.
            int color = colors[number * 2] >> 4;
            if (shots[number] == 0 || kiPerShot == 0 || power == 0 || color >= AuraColorCount)
                throw new InvalidDataException(
                    $"'{vsExePath}': fighter {number} has {shots[number]} shots (0x{ShotsAddress + number:X8}), {kiPerShot} ki per shot, " +
                    $"a power of {power} and the aura colour {color} (0x{AuraColorsAddress + number * 2:X8}).");

            fighters[i] = new FighterKiAttack(
                number, shots[number], kiPerShot, power,
                HandOffset(hands, number, 0), HandOffset(hands, number, values[nameof(DownHandOffset)]), HandOffset(hands, number, values[nameof(UpHandOffset)]),
                (One + (int)flames[i * 2], One + (int)flames[i * 2 + 1]),
                color,
                new FighterAuraForm(motionHeights[number * 2], Scale(motionScales, number)),
                new FighterAuraForm(uprightHeights[number * 2], Scale(uprightScales, number)));
        }

        return fighters;
    }

    private static (int X, int Y) HandOffset(ReadOnlySpan<byte> hands, int number, int offset)
    {
        int start = number * HandPairCount * 2 + offset;
        return ((sbyte)hands[start], (sbyte)hands[start + 1]);
    }

    private static GamePoint Scale(uint[] scales, int number)
        => new((int)scales[number * 4], (int)scales[number * 4 + 1], (int)scales[number * 4 + 2]);

    private static void CheckBlock(string vsExePath, PsxExecutable executable, string name, uint address, byte[] expected)
    {
        ReadOnlySpan<byte> bytes = executable.ReadBytes(name, address, expected.Length);
        int difference = bytes.CommonPrefixLength(expected);
        if (difference < expected.Length)
            throw new InvalidDataException(
                $"'{vsExePath}': '{name}' at 0x{address + difference:X8} holds 0x{bytes[difference]:X2}, expected 0x{expected[difference]:X2}.");
    }

    /// <summary>The instructions are checked by their upper half only: an impossible value would fail in the game.</summary>
    private static void CheckValues(string vsExePath, IReadOnlyDictionary<string, int> values)
    {
        string[] positive =
        [
            nameof(ChargeSteps), nameof(MinimumShots), nameof(BlastSpeed), nameof(MotionAppearSteps), nameof(TrailGrowth),
            nameof(FadeSteps), nameof(FadeColorStart), nameof(AuraColor), nameof(TrailFrontColor),
        ];
        foreach (string name in positive)
        {
            if (values[name] <= 0)
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {values[name]}, not a size.");
        }

        if (values[nameof(ChargeLimit)] != values[nameof(ChargeSteps)] + 1)
            throw new InvalidDataException(
                $"'{vsExePath}': '{nameof(ChargeLimit)}' is {values[nameof(ChargeLimit)]}, but '{nameof(ChargeSteps)}' is {values[nameof(ChargeSteps)]}.");
        if (values[nameof(KiCostColumn)] >= KiCostColumnCount || values[nameof(PowerColumn)] >= PowerColumnCount)
            throw new InvalidDataException(
                $"'{vsExePath}': '{nameof(KiCostColumn)}' is {values[nameof(KiCostColumn)]} and '{nameof(PowerColumn)}' is {values[nameof(PowerColumn)]}, not columns.");
        foreach (string name in new[] { nameof(DownHandOffset), nameof(UpHandOffset) })
        {
            if (values[name] is not (2 or 4))
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {values[name]}, not the place of a pair.");
        }
    }

    private int Value([CallerMemberName] string name = "") => _values[name];
}

/// <summary>The ki blasts and the aura of a fighter, as the game stores them.</summary>
/// <param name="Shots">The blasts of a full charge.</param>
/// <param name="LevelHand">Added to the place of the picture of the shot to give the hand, y down; then for a low and a high aim.</param>
/// <param name="FlameScale">The scale of the charge flame, in 1/4096.</param>
/// <param name="AuraColor">0 to 9.</param>
public sealed record FighterKiAttack(
    int Number, int Shots, int KiPerShot, int Power, (int X, int Y) LevelHand, (int X, int Y) DownHand, (int X, int Y) UpHand,
    (int X, int Y) FlameScale, int AuraColor, FighterAuraForm MotionAura, FighterAuraForm UprightAura);

/// <summary>The place and the size of one form of the aura.</summary>
/// <param name="Height">Above the ground point of the fighter.</param>
/// <param name="Scale">In 1/4096, along the axes of the model.</param>
public readonly record struct FighterAuraForm(int Height, GamePoint Scale);
