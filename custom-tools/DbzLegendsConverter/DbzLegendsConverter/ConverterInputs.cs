namespace DbzLegendsConverter;

/// <summary>The files the converter reads from the folder of files extracted from the disc.</summary>
public sealed class ConverterInputs
{
    public const string TitleExe = "TITLE.EXE";
    public const string SelectExe = "SELECT.EXE";
    public const string BootExe = "SLPS_003.55";
    public static readonly string TitleB = Path.Combine("SUB", "TITLE.B");
    public static readonly string UsagiB = Path.Combine("SUB", "USAGI.B");

    /// <summary>The pictures of the screen after a VS battle.</summary>
    public static readonly string VsExtB = Path.Combine("SUB", "VSEXT.B");

    public const string VsExe = "VS.EXE";

    /// <summary>The picture that holds the shadow of the fighters.</summary>
    public static readonly string EffectPicture = Path.Combine("CHR_DATA", "EFF_AUTO.B");

    /// <summary>The heads of the fighters in a battle, and the pictures of its display.</summary>
    public static readonly string FacePicture = Path.Combine("CHR_DATA", "FACE.B"), BattleHudPicture = Path.Combine("CHR_DATA", "OV_CHR_A.B");

    /// <summary>Every file with a fixed name. The music of the menus and the fighter archives are found from others.</summary>
    public static readonly IReadOnlyList<string> RequiredFiles =
    [
        TitleExe, TitleB, SelectExe, BootExe, UsagiB, VsExtB, VsExe, EffectPicture, FacePicture, BattleHudPicture,
        .. Enumerable.Range(1, VsExeConstants.ArenaCount).Select(ArenaTextures),
        .. BattleSoundSource.RequiredFiles,
    ];

    /// <summary>The folder of the audio tracks extracted from the disc.</summary>
    public const string TracksDirectory = "tracks";

    /// <summary>The end of the name of track 3 of the disc: the file without a number is track 2.</summary>
    public const string MenuMusicSuffix = " (1).wav";

    /// <summary>The end of the name of track 5 of the disc, which VS.EXE plays on the result screen.</summary>
    public const string ResultMusicSuffix = " (3).wav";

    private ConverterInputs(string inputDirectory, string menuMusicPath, string resultMusicPath)
    {
        InputDirectory = inputDirectory;
        MenuMusicPath = menuMusicPath;
        ResultMusicPath = resultMusicPath;
    }

    public string InputDirectory { get; }

    public string TitleExePath => Path.Combine(InputDirectory, TitleExe);

    public string TitleBPath => Path.Combine(InputDirectory, TitleB);

    public string VsExePath => Path.Combine(InputDirectory, VsExe);

    public string EffectPicturePath => Path.Combine(InputDirectory, EffectPicture);

    /// <summary>The images of arena <paramref name="number"/> (1 to 8), relative to the input folder.</summary>
    public static string ArenaTextures(int number) => Path.Combine("STG", $"STG{number}TX.B");

    public string SelectExePath => Path.Combine(InputDirectory, SelectExe);

    public string BootExePath => Path.Combine(InputDirectory, BootExe);

    public string UsagiBPath => Path.Combine(InputDirectory, UsagiB);

    public string VsExtBPath => Path.Combine(InputDirectory, VsExtB);

    public string MenuMusicPath { get; }

    public string ResultMusicPath { get; }

    /// <summary>Checks that every required file exists before anything is written.</summary>
    /// <exception cref="FileNotFoundException">A required file is missing; the message names it.</exception>
    public static ConverterInputs Open(string inputDirectory)
    {
        string fullDirectory = Path.GetFullPath(inputDirectory);
        Require(fullDirectory, RequiredFiles);
        return new ConverterInputs(fullDirectory, FindMenuMusic(fullDirectory), FindTrack(fullDirectory, ResultMusicSuffix));
    }

    /// <summary>Checks that files named by another input exist: the fighter archives, named in VS.EXE.</summary>
    /// <exception cref="FileNotFoundException">A file is missing; the message names it.</exception>
    public void Require(IEnumerable<string> relativePaths)
    {
        ArgumentNullException.ThrowIfNull(relativePaths);
        Require(InputDirectory, relativePaths);
    }

    private static void Require(string directory, IEnumerable<string> relativePaths)
    {
        foreach (string relativePath in relativePaths)
        {
            string path = Path.Combine(directory, relativePath);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Missing input file '{relativePath}' in '{directory}'.", path);
        }
    }

    /// <summary>The track the menus play.</summary>
    /// <exception cref="FileNotFoundException">There is not exactly one such file.</exception>
    public static string FindMenuMusic(string inputDirectory) => FindTrack(inputDirectory, MenuMusicSuffix);

    /// <summary>A track of the disc. Its name starts with the title of the disc, so it is found by its end.</summary>
    /// <exception cref="FileNotFoundException">There is not exactly one such file.</exception>
    public static string FindTrack(string inputDirectory, string suffix)
    {
        string directory = Path.Combine(inputDirectory, TracksDirectory);
        string[] files = Directory.Exists(directory)
            ? Directory.GetFiles(directory).Where(file => file.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)).ToArray()
            : Array.Empty<string>();
        if (files.Length != 1)
            throw new FileNotFoundException($"Expected one input file '*{suffix}' in '{directory}', found {files.Length}.");

        return files[0];
    }
}
