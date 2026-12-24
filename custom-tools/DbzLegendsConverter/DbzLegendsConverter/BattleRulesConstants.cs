using System.Runtime.CompilerServices;

namespace DbzLegendsConverter;

/// <summary>
/// The values of the rules of the teams and of the display of a battle, read from VS.EXE. The addresses were read in the raw
/// instructions of the file on 2026-12-23 (openspec/changes/add-battle-teams-and-hud, task 1.1). The values are those of the
/// game: durations in steps, speeds per step, lengths in pixels.
/// </summary>
public sealed class BattleRulesConstants
{
    public const int TeamSize = 3;

    /// <summary>The colours of each half of the central gauge.</summary>
    public const int GradientColors = 128;

    /// <summary>What divides the factors of a contribution to POWER BALANCE.</summary>
    public const int AdvantageDivisor = 4;

    /// <summary>The colour that shows a picture as it is.</summary>
    public const int PlainColor = 0x80;

    // InitSlotRecords @ 0x800594B4: three 16-bit values per fighter, y down.
    private const uint Team1PlacesAddress = 0x80083DBA, Team2PlacesAddress = 0x80083DDE;

    // InitCentralGaugeBar @ 0x80059E94: the colours of the console, one per pixel of the bar.
    private const uint Team1GradientAddress = 0x800842B8, Team2GradientAddress = 0x800843B8;

    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // RunBattleRound @ 0x80055F94: POWER BALANCE, and the factors of the smaller team, for team 1 then for team 2.
        new ExeConstant(nameof(BalanceLimit), 0x80055FF4, 0x3402, "ori v0,zero,0x7530"),
        new ExeConstant(nameof(OneAgainstThree), 0x800560D8, 0x3410, "ori s0,zero,0x5"),
        new ExeConstant(nameof(TwoAgainstThree), 0x800560E0, 0x3410, "ori s0,zero,0x8"),
        new ExeConstant(nameof(OneAgainstTwo), 0x800560E4, 0x3410, "ori s0,zero,0x6"),
        // RunBattleManagerFrame @ 0x8005A5B0.
        new ExeConstant(nameof(MaximumHealth), 0x8005A648, 0x3402, "ori v0,zero,0x640"),
        new ExeConstant(nameof(MaximumCombo), 0x8005A6CC, 0x3402, "ori v0,zero,0x63"),
        new ExeConstant(nameof(KnockOutSteps), 0x8005A7DC, 0x3402, "ori v0,zero,0x40"),
        // RunBattleRound: how a fighter leaves, by the steps left. It blinks while (left - 5) is under 19.
        new ExeConstant(nameof(BlinkEndOffset), 0x80056D04, 0x2462, "addiu v0,v1,-0x5"),
        new ExeConstant(nameof(BlinkStepCount), 0x80056D08, 0x2C42, "sltiu v0,v0,0x13"),
        new ExeConstant(nameof(BrightenLimit), 0x80056D44, 0x2842, "slti v0,v0,0x11"),
        new ExeConstant(nameof(BrightenStep), 0x80056D78, 0x2442, "addiu v0,v0,0x20"),
        new ExeConstant(nameof(FlashStepsLeft), 0x80056D8C, 0x3402, "ori v0,zero,0xe"),
        new ExeConstant(nameof(FlashRise), 0x80056DA0, 0x3405, "ori a1,zero,0x10"),
        new ExeConstant(nameof(FlashFadeStepsLeft), 0x80056D94, 0x3402, "ori v0,zero,0x4"),
        new ExeConstant(nameof(FlashFall), 0x80056DB8, 0x3405, "ori a1,zero,0x40"),
        // The same function: how long a face stays after the attack or the reaction.
        new ExeConstant(nameof(FaceSteps), 0x80056F7C, 0x3408, "ori t0,zero,0x8"),
        // RunBattleManagerFrame: the bar of the health follows the health.
        new ExeConstant(nameof(HealthFastGap), 0x8005B208, 0x2842, "slti v0,v0,0x14"),
        new ExeConstant(nameof(HealthFastStep), 0x8005B218, 0x2482, "addiu v0,a0,-0x14"),
        new ExeConstant(nameof(HealthSlowStep), 0x8005B210, 0x2482, "addiu v0,a0,-0x1"),
        // InitSlotRecords @ 0x800594B4: the record of the chains before the first one.
        new ExeConstant(nameof(FirstRecord), 0x80059E58, 0x3402, "ori v0,zero,0x1"),
        // RunBattleManagerFrame: the banner of the record comes in by 2 up to 16, then stays.
        new ExeConstant(nameof(RecordMoveEnd), 0x8005C210, 0x3402, "ori v0,zero,0x10"),
        new ExeConstant(nameof(RecordMoveStep), 0x8005C36C, 0x2442, "addiu v0,v0,0x2"),
        new ExeConstant(nameof(RecordHoldSteps), 0x8005C22C, 0x3402, "ori v0,zero,0x40"),
        // UpdateCentralGaugeBar @ 0x8005C6E4.
        new ExeConstant(nameof(GaugeScrollMaximum), 0x8005C758, 0x3402, "ori v0,zero,0x8"),
        new ExeConstant(nameof(GaugeFollowStep), 0x8005C830, 0x2462, "addiu v0,v1,0xeb"),
        // InitializeSoundSystem: a random number, its last bits, then the first sequence.
        new ExeConstant(nameof(MusicMask), 0x8005D6EC, 0x3042, "andi v0,v0,0x7"),
        new ExeConstant(nameof(FirstMusic), 0x8005D6F0, 0x3442, "ori v0,v0,0x8"),
        // 0x8005EE5C: the volume of the fight and the one of the opening. Its caller at START gives the length of the ramp,
        // the one that starts a super attack gives a longer one.
        new ExeConstant(nameof(MusicVolume), 0x8005EE94, 0x3402, "ori v0,zero,0x52"),
        new ExeConstant(nameof(OpeningMusicVolume), 0x8005EED4, 0x3402, "ori v0,zero,0x36"),
        new ExeConstant(nameof(MusicRampSteps), 0x800292B8, 0x3406, "ori a2,zero,0x10"),
        // FUN_80042054 gives its first level to the veil of the screen, and main lights the screen by this step when a battle
        // starts. The level is the colour of a white texture: the screen is all black from 0x80.
        new ExeConstant(nameof(StartFadeLevel), 0x80042184, 0x3402, "ori v0,zero,0x80"),
        new ExeConstant(nameof(StartFadeStep), 0x80062458, 0x3405, "ori a1,zero,0x4"),
        // The task of the music then darkens the screen in the same way.
        new ExeConstant(nameof(EndFadeStep), 0x800292CC, 0x3402, "ori v0,zero,0x4"),
        new ExeConstant(nameof(EndFadeLevel), 0x800292E8, 0x2C42, "sltiu v0,v0,0x80"),
        new ExeConstant(nameof(SuperAttackMusicSteps), 0x8005644C, 0x3406, "ori a2,zero,0x28"),
    };

    public static readonly IReadOnlyList<ExeFormula> Formulas = new[]
    {
        // Contribution x factor / 4, for the fighters of team 1, then for those of team 2.
        new ExeFormula("AdvantageDivisor", 0x80056114, 0x00440018, 0x00001012, 0x04410002, 0x00000000, 0x24420003, 0x00021083),
        new ExeFormula("AdvantageDivisor", 0x8005619C, 0x00440018, 0x00001012, 0x04410002, 0x00000000, 0x24420003, 0x00021083),
    };

    // The factors of team 2, which are those of team 1.
    private static readonly (string Team1Name, ExeConstant Team2)[] Mirrored =
    [
        (nameof(OneAgainstThree), new ExeConstant("OneAgainstThree of team 2", 0x80056160, 0x3410, "ori s0,zero,0x5")),
        (nameof(TwoAgainstThree), new ExeConstant("TwoAgainstThree of team 2", 0x80056168, 0x3410, "ori s0,zero,0x8")),
        (nameof(OneAgainstTwo), new ExeConstant("OneAgainstTwo of team 2", 0x8005616C, 0x3410, "ori s0,zero,0x6")),
    ];

    private readonly IReadOnlyDictionary<string, int> _values;

    private BattleRulesConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
    }

    public int BalanceLimit => Value();
    public int OneAgainstThree => Value();
    public int TwoAgainstThree => Value();
    public int OneAgainstTwo => Value();
    public int MaximumHealth => Value();
    public int MaximumCombo => Value();
    public int KnockOutSteps => Value();
    public int BlinkEndOffset => Value();
    public int BlinkStepCount => Value();
    public int BrightenLimit => Value();
    public int BrightenStep => Value();
    public int FlashStepsLeft => Value();
    public int FlashRise => Value();
    public int FlashFadeStepsLeft => Value();
    public int FlashFall => Value();
    public int FaceSteps => Value();
    public int HealthFastGap => Value();
    public int HealthFastStep => Value();
    public int HealthSlowStep => Value();
    public int FirstRecord => Value();
    public int RecordMoveEnd => Value();
    public int RecordMoveStep => Value();
    public int RecordHoldSteps => Value();
    public int GaugeScrollMaximum => Value();
    public int GaugeFollowStep => Value();
    public int MusicMask => Value();
    public int FirstMusic => Value();
    public int MusicVolume => Value();
    public int OpeningMusicVolume => Value();
    public int MusicRampSteps => Value();
    public int StartFadeLevel => Value();
    public int StartFadeStep => Value();
    public int EndFadeStep => Value();
    public int EndFadeLevel => Value();
    public int SuperAttackMusicSteps => Value();

    /// <summary>The start places of each team, y down.</summary>
    public IReadOnlyList<GamePoint> Team1Places { get; private init; } = [];
    public IReadOnlyList<GamePoint> Team2Places { get; private init; } = [];

    /// <summary>The colours of the bar of each team, in the format of the console.</summary>
    public ReadOnlyMemory<byte> Team1Gradient { get; private init; }
    public ReadOnlyMemory<byte> Team2Gradient { get; private init; }

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not the expected executable; the message names the value and its
    /// address.</exception>
    public static BattleRulesConstants Read(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        IReadOnlyDictionary<string, int> values = executable.ReadConstants(Table);
        executable.CheckFormulas(Formulas);
        CheckValues(vsExePath, values, executable.ReadConstants(Mirrored.Select(pair => pair.Team2).ToArray()));

        return new BattleRulesConstants(values)
        {
            Team1Places = ReadPlaces(executable, nameof(Team1Places), Team1PlacesAddress),
            Team2Places = ReadPlaces(executable, nameof(Team2Places), Team2PlacesAddress),
            Team1Gradient = ReadGradient(executable, nameof(Team1Gradient), Team1GradientAddress),
            Team2Gradient = ReadGradient(executable, nameof(Team2Gradient), Team2GradientAddress),
        };
    }

    private static GamePoint[] ReadPlaces(PsxExecutable executable, string name, uint address)
        => executable.File.ReadInt16s(address, TeamSize * 3, name).Chunk(3).Select(place => new GamePoint(place[0], place[1], place[2])).ToArray();

    private static byte[] ReadGradient(PsxExecutable executable, string name, uint address)
        => executable.ReadBytes(name, address, GradientColors * sizeof(ushort)).ToArray();

    /// <summary>The instructions are checked by their upper half only: an impossible value would fail in the game.</summary>
    private static void CheckValues(string vsExePath, IReadOnlyDictionary<string, int> values, IReadOnlyDictionary<string, int> team2)
    {
        foreach ((string name, int value) in values)
        {
            bool isNegative = name is nameof(BlinkEndOffset) or nameof(HealthFastStep) or nameof(HealthSlowStep);
            if (isNegative ? value >= 0 : value <= 0)
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {value}, expected a {(isNegative ? "negative" : "positive")} value.");
        }

        foreach ((string name, ExeConstant mirrored) in Mirrored)
        {
            if (values[name] != team2[mirrored.Name])
                throw new InvalidDataException(
                    $"'{vsExePath}': '{mirrored.Name}' at 0x{mirrored.Address:X8} is {team2[mirrored.Name]}, and '{name}' is {values[name]}.");
        }

        // The moments of a K.-O., in their order.
        int blinkStart = values[nameof(BlinkStepCount)] - 1 - values[nameof(BlinkEndOffset)];
        int[] stepsLeft = [values[nameof(KnockOutSteps)], blinkStart, values[nameof(BrightenLimit)] - 1, values[nameof(FlashStepsLeft)], values[nameof(FlashFadeStepsLeft)]];
        if (!stepsLeft.SequenceEqual(stepsLeft.OrderDescending().Distinct()))
            throw new InvalidDataException($"'{vsExePath}': the moments of a K.-O. are not in their order: {string.Join(", ", stepsLeft)} steps left.");
    }

    private int Value([CallerMemberName] string name = "") => _values[name];
}
