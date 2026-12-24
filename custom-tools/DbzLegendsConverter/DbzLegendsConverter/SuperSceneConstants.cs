using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace DbzLegendsConverter;

/// <summary>
/// The tables of the super attack scenes, read from VS.EXE. The addresses were read in the raw instructions of the file on
/// 2026-12-23 (openspec/changes/add-battle-super-scenes, task 1.1). Places are in the game's axes, y down.
/// </summary>
public sealed class SuperSceneConstants
{
    public const int CharacterCount = 38;
    public const int RoleCount = 6;

    /// <summary>The scenes have the numbers 1 to 53; two of them are empty, see <see cref="SuperSceneInfo.IsUsed"/>.</summary>
    public const int SceneCount = 53;

    // FUN_80035030: up to three scenes per character number.
    private const uint CharacterScenesAddress = 0x80082164;
    private const int ScenesPerCharacter = 3;

    // FUN_80035764: one file name per scene number.
    private const uint SceneFilesAddress = 0x80081A50;
    private const int SceneFileNameSize = 0x1B;

    // RenderBattleScene3D @ 0x800358B8: one byte per scene number. FUN_80036A64: one 16-bit value per scene number.
    private const uint MusicAddress = 0x8008222C, DamageAddress = 0x80082264;

    // FUN_80036A64: three 16-bit values per role.
    private const uint PlacesAddress = 0x800822D0;

    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // FUN_80035030, for an attacker that is this character: its two teammates too, only the first one, or none.
        new ExeConstant(nameof(GroupCharacter), 0x800353D8, 0x3402, "ori v0,zero,0x24"),
        new ExeConstant(nameof(GroupSceneOfTwo), 0x80035414, 0x3407, "ori a3,zero,0x34"),
        new ExeConstant(nameof(GroupSceneOfThree), 0x8003541C, 0x3407, "ori a3,zero,0x35"),
        new ExeConstant(nameof(GroupSceneAlone), 0x80035424, 0x3407, "ori a3,zero,0x33"),
        // FUN_80036A64: the bonus is for the scene 1, whose number is in s1.
        new ExeConstant(nameof(BonusCharacter), 0x80036BE4, 0x3402, "ori v0,zero,0x2"),
        new ExeConstant(nameof(BonusHealth), 0x80036BF0, 0x2482, "addiu v0,a0,-0x5"),
        new ExeConstant(nameof(KiAfterScene), 0x80036C34, 0x3406, "ori a2,zero,0x3e80"),
    };

    /// <summary>The instructions that take the address of each table.</summary>
    public static readonly IReadOnlyList<ExeFormula> Formulas = new[]
    {
        new ExeFormula("CharacterScenes", 0x80035440, 0x3C038008, 0x24632164),
        new ExeFormula("CharacterScenes", 0x80035498, 0x3C048008, 0x24842164, 0x00021840, 0x00621821, 0x00642021),
        new ExeFormula("CharacterScenes", 0x800354D8, 0x00021840, 0x00621821, 0x3C018008, 0x24212164, 0x00230821, 0x90220000),
        new ExeFormula("SceneFiles", 0x800357FC, 0x3C118008, 0x26311A50, 0x000220C0, 0x00822023, 0x00042080),
        new ExeFormula("Music", 0x800364DC, 0x3C018008, 0x2421222C, 0x00220821, 0x90240000),
        new ExeFormula("Damage", 0x80036B9C, 0x3C018008, 0x24212264, 0x00230821, 0x94220000, 0x00000000, 0x00822023),
        new ExeFormula("BonusScene", 0x80036BC0, 0x1451000E),
        new ExeFormula("Places", 0x80036F84, 0x3C018008, 0x242122D0),
        new ExeFormula("Places", 0x80036FA0, 0x3C018008, 0x242122D2),
        new ExeFormula("Places", 0x80036FBC, 0x3C018008, 0x242122D4),
    };

    private readonly IReadOnlyDictionary<string, int> _values;

    private SuperSceneConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
    }

    /// <summary>The character whose scene depends on its teammates.</summary>
    public int GroupCharacter => _values[nameof(GroupCharacter)];

    /// <summary>Its scene when only its first teammate is the same character.</summary>
    public int GroupSceneOfTwo => _values[nameof(GroupSceneOfTwo)];
    public int GroupSceneOfThree => _values[nameof(GroupSceneOfThree)];
    public int GroupSceneAlone => _values[nameof(GroupSceneAlone)];

    /// <summary>The scene where <see cref="BonusCharacter"/> takes more health.</summary>
    public const int BonusScene = 1;

    public int BonusCharacter => _values[nameof(BonusCharacter)];

    /// <summary>What the bonus adds to the health of the target: a negative number.</summary>
    public int BonusHealth => _values[nameof(BonusHealth)];
    public int KiAfterScene => _values[nameof(KiAfterScene)];

    /// <summary>The scenes of the characters 1 to 38, by number minus one.</summary>
    public IReadOnlyList<IReadOnlyList<int>> CharacterScenes { get; private init; } = [];

    /// <summary>The scenes that a character plays. A team has nobody twice, so the group rule always gives the scene of one alone.</summary>
    public IReadOnlyList<int> ScenesOf(int character) => character == GroupCharacter ? [GroupSceneAlone] : CharacterScenes[character - 1];

    /// <summary>The scenes 1 to 53, by number minus one.</summary>
    public IReadOnlyList<SuperSceneInfo> Scenes { get; private init; } = [];

    /// <summary>Where the fighters stand after a scene, by role: the attacker, its teammates, the target, its teammates.</summary>
    public IReadOnlyList<GamePoint> Places { get; private init; } = [];

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not the expected executable; the message names the value and its
    /// address.</exception>
    public static SuperSceneConstants Read(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        IReadOnlyDictionary<string, int> values = executable.ReadConstants(Table);
        executable.CheckFormulas(Formulas);
        SuperSceneInfo[] scenes = ReadScenes(vsExePath, executable);
        foreach (string name in new[] { nameof(GroupSceneAlone), nameof(GroupSceneOfTwo), nameof(GroupSceneOfThree) })
            RequireScene(vsExePath, scenes, name, values[name]);
        if (values[nameof(GroupCharacter)] is < 1 or > CharacterCount)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(GroupCharacter)}' is {values[nameof(GroupCharacter)]}, not a character.");
        if (values[nameof(BonusHealth)] >= 0)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(BonusHealth)}' is {values[nameof(BonusHealth)]}, not a loss.");

        short[] places = executable.File.ReadInt16s(PlacesAddress, RoleCount * 3, nameof(Places));
        return new SuperSceneConstants(values)
        {
            Scenes = scenes,
            CharacterScenes = ReadCharacterScenes(vsExePath, executable, scenes),
            Places = places.Chunk(3).Select(place => new GamePoint(place[0], place[1], place[2])).ToArray(),
        };
    }

    private static SuperSceneInfo[] ReadScenes(string vsExePath, PsxExecutable executable)
    {
        ReadOnlySpan<byte> files = executable.ReadBytes("SceneFiles", SceneFilesAddress, (SceneCount + 1) * SceneFileNameSize);
        ReadOnlySpan<byte> music = executable.ReadBytes("Music", MusicAddress, SceneCount + 1);
        ReadOnlySpan<byte> damage = executable.ReadBytes("Damage", DamageAddress, (SceneCount + 1) * sizeof(ushort));
        var scenes = new SuperSceneInfo[SceneCount];
        for (int number = 1; number <= SceneCount; number++)
        {
            string name = Encoding.ASCII.GetString(files.Slice(number * SceneFileNameSize, SceneFileNameSize)).TrimEnd('\0');
            Match match = Regex.Match(name, @"^\\(CH_BIN[12])\\(CH_[0-9NO_]+)\.BIN;1$");
            if (!match.Success)
                throw new InvalidDataException(
                    $"'{vsExePath}': 'SceneFiles' at 0x{SceneFilesAddress + number * SceneFileNameSize:X8} is not the name of a scene file.");
            scenes[number - 1] = new SuperSceneInfo(
                number, match.Groups[1].Value, match.Groups[2].Value, music[number],
                BinaryPrimitives.ReadUInt16LittleEndian(damage[(number * sizeof(ushort))..]));
        }

        return scenes;
    }

    /// <summary>A 0 ends the list of a character.</summary>
    private static int[][] ReadCharacterScenes(string vsExePath, PsxExecutable executable, SuperSceneInfo[] scenes)
    {
        ReadOnlySpan<byte> bytes = executable.ReadBytes(nameof(CharacterScenes), CharacterScenesAddress, (CharacterCount + 1) * ScenesPerCharacter);
        var characters = new int[CharacterCount][];
        for (int number = 1; number <= CharacterCount; number++)
        {
            int[] list = bytes.Slice(number * ScenesPerCharacter, ScenesPerCharacter).ToArray().TakeWhile(scene => scene != 0).Select(scene => (int)scene).ToArray();
            foreach (int scene in list.DefaultIfEmpty())
                RequireScene(vsExePath, scenes, $"{nameof(CharacterScenes)} of {number}", scene);
            characters[number - 1] = list;
        }

        return characters;
    }

    private static void RequireScene(string vsExePath, SuperSceneInfo[] scenes, string name, int number)
    {
        if (number is < 1 or > SceneCount || !scenes[number - 1].IsUsed)
            throw new InvalidDataException($"'{vsExePath}': '{name}' is {number}, not a scene.");
    }
}

/// <param name="Directory">The folder of its file on the disc.</param>
/// <param name="Name">The name of its file, without extension. Two numbers can share one.</param>
/// <param name="Music">The number of its sequence.</param>
public sealed record SuperSceneInfo(int Number, string Directory, string Name, int Music, int Damage)
{
    private const string EmptyName = "CH_NO";

    public bool IsUsed => Name != EmptyName;

    /// <summary>Its file, relative to the input folder.</summary>
    public string File => Path.Combine(Directory, Name + ".BIN");
}
