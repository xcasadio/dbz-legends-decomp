namespace DbzLegendsConverter;

/// <summary>The files the converter reads from the folder of files extracted from the disc.</summary>
public sealed class ConverterInputs
{
    public const string TitleExe = "TITLE.EXE";
    public static readonly string TitleB = Path.Combine("SUB", "TITLE.B");

    public const string VsExe = "VS.EXE";

    /// <summary>The picture that holds the shadow of the fighters.</summary>
    public static readonly string EffectPicture = Path.Combine("CHR_DATA", "EFF_AUTO.B");

    private static readonly string[] RequiredFiles =
    [
        TitleExe, TitleB, VsExe, EffectPicture, .. Enumerable.Range(1, VsExeConstants.ArenaCount).Select(ArenaTextures),
        .. BattleSoundSource.RequiredFiles,
    ];

    private ConverterInputs(string inputDirectory)
    {
        InputDirectory = inputDirectory;
    }

    public string InputDirectory { get; }

    public string TitleExePath => Path.Combine(InputDirectory, TitleExe);

    public string TitleBPath => Path.Combine(InputDirectory, TitleB);

    public string VsExePath => Path.Combine(InputDirectory, VsExe);

    public string EffectPicturePath => Path.Combine(InputDirectory, EffectPicture);

    /// <summary>The images of arena <paramref name="number"/> (1 to 8), relative to the input folder.</summary>
    public static string ArenaTextures(int number) => Path.Combine("STG", $"STG{number}TX.B");

    /// <summary>Checks that every required file exists before anything is written.</summary>
    /// <exception cref="FileNotFoundException">A required file is missing; the message names it.</exception>
    public static ConverterInputs Open(string inputDirectory)
    {
        string fullDirectory = Path.GetFullPath(inputDirectory);
        var inputs = new ConverterInputs(fullDirectory);
        inputs.Require(RequiredFiles);
        return inputs;
    }

    /// <summary>Checks that files named by another input exist: the fighter archives, named in VS.EXE.</summary>
    /// <exception cref="FileNotFoundException">A file is missing; the message names it.</exception>
    public void Require(IEnumerable<string> relativePaths)
    {
        ArgumentNullException.ThrowIfNull(relativePaths);
        foreach (string relativePath in relativePaths)
        {
            string path = Path.Combine(InputDirectory, relativePath);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Missing input file '{relativePath}' in '{InputDirectory}'.", path);
        }
    }
}
