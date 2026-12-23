using System.Runtime.CompilerServices;

namespace DbzLegendsConverter;

/// <summary>
/// The values of the fighters driven by the game, read from VS.EXE. The addresses were read in the raw instructions of the
/// file on 2026-12-23 (openspec/changes/add-fighter-ai). The values are those of the game: durations in steps, ki in
/// hundreds, chances out of 100.
/// </summary>
public sealed class FighterAiConstants
{
    public const int DifficultyCount = 3;
    public const int VariantCount = 6;

    /// <summary>
    /// The profiles of a difficulty start this number of entries after those of the one before. The table has 3 x 38 entries,
    /// but the game multiplies by 37 (<see cref="Formulas"/>), so in super and potara its fighters have the profile of a
    /// neighbour. 37 here gives back that behaviour.
    /// </summary>
    public const int ProfilesPerDifficulty = BattleFlightConstants.FighterCount;

    private const uint ProfilesAddress = 0x800807A4;
    private const uint AlertAddress = 0x80080A38;
    private const int MaximumSteps = 40, MaximumKiHundreds = 160;

    /// <summary>The tables of variants, in the order of the bytes of a profile.</summary>
    private static readonly VariantTable[] Tables =
    [
        new("Defense", 0x80080204, 'd', 'p', 'p'),
        new("Reaction", 0x8008021C, 'd'),
        new("Aura", 0x80080234, 'k', 'p', 'k', 'p', 'k', 'p', 'k', 'p'),
        new("Near", 0x8008024C, 'k', 'p', 'p', 'p', 'd', 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'd', 'd'),
        new("Medium", 0x80080264, 'k', 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'd', 'd'),
        new("Far", 0x8008027C, 'k', 'p', 'p', 'p', 'p', 'd', 'd', 'k', 'p'),
        new("VeryFar", 0x80080294, 'k', 'p', 'p', 'p', 'p', 'd', 'd', 'k', 'p'),
        new("Combo", 0x800802AC, 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'p', 'p'),
        // Six rows of six bytes; the last byte of each is not used.
        new("FollowUp", 0x800802C4, Enumerable.Repeat("pppppp", 6).SelectMany(row => row).ToArray()),
    ];

    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // SelectAiFighterCommand @ 0x80023890.
        new ExeConstant(nameof(HesitationSteps), 0x80023A94, 0x2842, "slti v0,v0,0x28"),
        new ExeConstant(nameof(ShotRepeats), 0x80023F04, 0x2842, "slti v0,v0,0x6"),
        new ExeConstant(nameof(NormalAlertPercent), 0x80023F54, 0x3410, "ori s0,zero,0x1e"),
        new ExeConstant(nameof(SuperAlertPercent), 0x80023F5C, 0x3410, "ori s0,zero,0x28"),
        new ExeConstant(nameof(PotaraAlertPercent), 0x80023F60, 0x3410, "ori s0,zero,0x32"),
        new ExeConstant(nameof(ShotAlertSteps), 0x80023FB4, 0x3402, "ori v0,zero,0xa0"),
        new ExeConstant(nameof(StrikeRepeats), 0x8002400C, 0x2842, "slti v0,v0,0x5"),
        new ExeConstant(nameof(StrikeAlertSteps), 0x800240BC, 0x3403, "ori v1,zero,0x64"),
        new ExeConstant(nameof(EvadeKi), 0x80024134, 0x2842, "slti v0,v0,0x14"),
        new ExeConstant(nameof(AlertLaunchSteps), 0x80024370, 0x2842, "slti v0,v0,0x4"),
        new ExeConstant(nameof(AlertRushSteps), 0x800244E0, 0x2842, "slti v0,v0,0x10"),
        new ExeConstant(nameof(RetreatSteps), 0x800249AC, 0x2842, "slti v0,v0,0x14"),
        new ExeConstant(nameof(FullKi), 0x80024AA0, 0x2842, "slti v0,v0,0xa0"),
        new ExeConstant(nameof(GuardSteps), 0x80024B70, 0x2842, "slti v0,v0,0xa"),
        // SelectAiDistanceBandCommand @ 0x80024C78.
        new ExeConstant(nameof(NearDistance), 0x80024CE8, 0x2882, "slti v0,a0,0x30"),
        new ExeConstant(nameof(HeightGap), 0x80024DE8, 0x2842, "slti v0,v0,0x19"),
        new ExeConstant(nameof(MediumDistance), 0x80024F8C, 0x2882, "slti v0,a0,0x60"),
        new ExeConstant(nameof(FarDistance), 0x80024F94, 0x2882, "slti v0,a0,0x200"),
        // RollAiState1cChance: the evasion.
        new ExeConstant(nameof(NormalEvadeBonus), 0x80025C60, 0x2610, "addiu s0,s0,0xa"),
        new ExeConstant(nameof(SuperEvadeBonus), 0x80025C68, 0x2610, "addiu s0,s0,0xf"),
        new ExeConstant(nameof(PotaraEvadeBonus), 0x80025C6C, 0x2610, "addiu s0,s0,0x14"),
        new ExeConstant(nameof(LaunchRepeats), 0x80025CCC, 0x28A2, "slti v0,a1,0x5"),
        new ExeConstant(nameof(LaunchAlertSteps), 0x80025D7C, 0x3402, "ori v0,zero,0x78"),
        // The counter @ 0x80025F38. Its limit of ki is not in hundreds.
        new ExeConstant(nameof(CounterAttackerKi), 0x80025FF4, 0x2842, "slti v0,v0,0x10"),
        new ExeConstant(nameof(NormalCounterBonus), 0x80026164, 0x2484, "addiu a0,a0,0x19"),
        new ExeConstant(nameof(SuperCounterBonus), 0x8002616C, 0x2484, "addiu a0,a0,0x23"),
        new ExeConstant(nameof(PotaraCounterBonus), 0x80026170, 0x2484, "addiu a0,a0,0x2d"),
        // The hit of a fighter that no player chose @ 0x8004EE48.
        new ExeConstant(nameof(RetaliationSteps), 0x8004F318, 0x3403, "ori v1,zero,0x3c"),
    };

    public static readonly IReadOnlyList<ExeFormula> Formulas = new[]
    {
        // InitSlotRecords @ 0x800594B4: ((d x 8 + d) x 4 + d) - 1, before the number of the fighter is added.
        new ExeFormula("ProfileIndex", 0x80059504, 0x000310C0, 0x00431021, 0x00021080, 0x00431021, 0x2444FFFF),
    };

    private readonly IReadOnlyDictionary<string, int> _values;

    private FighterAiConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
    }

    public int HesitationSteps => Value();
    public int ShotRepeats => Value();
    public int NormalAlertPercent => Value();
    public int SuperAlertPercent => Value();
    public int PotaraAlertPercent => Value();
    public int ShotAlertSteps => Value();
    public int StrikeRepeats => Value();
    public int StrikeAlertSteps => Value();
    public int EvadeKi => Value();
    public int AlertLaunchSteps => Value();
    public int AlertRushSteps => Value();
    public int RetreatSteps => Value();
    public int FullKi => Value();
    public int GuardSteps => Value();
    public int NearDistance => Value();
    public int HeightGap => Value();
    public int MediumDistance => Value();
    public int FarDistance => Value();
    public int NormalEvadeBonus => Value();
    public int SuperEvadeBonus => Value();
    public int PotaraEvadeBonus => Value();
    public int LaunchRepeats => Value();
    public int LaunchAlertSteps => Value();
    public int CounterAttackerKi => Value();
    public int NormalCounterBonus => Value();
    public int SuperCounterBonus => Value();
    public int PotaraCounterBonus => Value();
    public int RetaliationSteps => Value();

    /// <summary>The bytes of the six variants of each table, in the order of <see cref="Tables"/>.</summary>
    public IReadOnlyList<IReadOnlyList<byte[]>> Variants { get; private init; } = [];

    /// <summary>The bytes of the habits of an alert fighter, one row for each table.</summary>
    public IReadOnlyList<byte[]> Alert { get; private init; } = [];

    /// <summary>The profiles in the order of the table of the game: one variant number for each table.</summary>
    public IReadOnlyList<byte[]> Profiles { get; private init; } = [];

    /// <param name="difficulty">0 for normal, 1 for super, 2 for potara.</param>
    /// <param name="fighter">The number of the fighter, 1 to 38.</param>
    public byte[] Profile(int difficulty, int fighter) => Profiles[difficulty * ProfilesPerDifficulty + fighter - 1];

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not the expected executable; the message names the value and its
    /// address.</exception>
    public static FighterAiConstants Read(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        IReadOnlyDictionary<string, int> values = executable.ReadConstants(Table);
        foreach ((string name, int value) in values)
        {
            if (value <= 0)
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {value}, not above zero.");
        }

        executable.CheckFormulas(Formulas);
        return new FighterAiConstants(values)
        {
            Variants = Tables.Select(table => ReadVariants(vsExePath, executable, table)).ToArray(),
            Alert = ReadAlert(vsExePath, executable),
            Profiles = ReadProfiles(vsExePath, executable),
        };
    }

    private static byte[][] ReadVariants(string vsExePath, PsxExecutable executable, VariantTable table)
        => executable.ReadWords(table.Name, table.Address, VariantCount)
            .Select((address, variant) => ReadRow(vsExePath, executable, table, $"{table.Name} {variant}", address))
            .ToArray();

    private static byte[][] ReadAlert(string vsExePath, PsxExecutable executable)
    {
        uint[] rows = executable.ReadWords(nameof(Alert), AlertAddress, Tables.Length);
        return Tables.Select((table, i) => ReadRow(vsExePath, executable, table, $"{nameof(Alert)} {table.Name}", rows[i])).ToArray();
    }

    private static byte[] ReadRow(string vsExePath, PsxExecutable executable, VariantTable table, string name, uint address)
    {
        byte[] row = executable.ReadBytes(name, address, table.Columns.Length).ToArray();
        for (int i = 0; i < row.Length; i++)
        {
            int maximum = table.Columns[i] switch { 'p' => 100, 'k' => MaximumKiHundreds, _ => MaximumSteps };
            if (row[i] > maximum)
                throw new InvalidDataException($"'{vsExePath}': '{name}' at 0x{address + i:X8} is {row[i]}, more than {maximum}.");
        }

        return row;
    }

    private static byte[][] ReadProfiles(string vsExePath, PsxExecutable executable)
    {
        uint[] addresses = executable.ReadWords(nameof(Profiles), ProfilesAddress, DifficultyCount * BattleFlightConstants.FighterCount);
        return addresses.Select((address, i) =>
        {
            byte[] profile = executable.ReadBytes($"Profile {i}", address, Tables.Length).ToArray();
            int wrong = Array.FindIndex(profile, variant => variant >= VariantCount);
            if (wrong >= 0)
                throw new InvalidDataException(
                    $"'{vsExePath}': 'Profile {i}' at 0x{address + wrong:X8} asks for the variant {profile[wrong]} of '{Tables[wrong].Name}'.");
            return profile;
        }).ToArray();
    }

    private int Value([CallerMemberName] string name = "") => _values[name];

    /// <param name="Columns">What each byte is: a chance (p), hundreds of ki (k) or a duration (d).</param>
    private sealed record VariantTable(string Name, uint Address, params char[] Columns);
}
