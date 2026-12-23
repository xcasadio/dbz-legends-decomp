namespace DbzLegendsConverter;

/// <summary>The files the converter reads from the folder of files extracted from the disc.</summary>
public sealed class ConverterInputs
{
    public const string TitleExe = "TITLE.EXE";
    public static readonly string TitleB = Path.Combine("SUB", "TITLE.B");

    public const string VsExe = "VS.EXE";

    private static readonly string[] RequiredFiles =
    [
        TitleExe, TitleB, VsExe, .. Enumerable.Range(1, VsExeConstants.ArenaCount).Select(ArenaTextures),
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

    /// <summary>The images of arena <paramref name="number"/> (1 to 8), relative to the input folder.</summary>
    public static string ArenaTextures(int number) => Path.Combine("STG", $"STG{number}TX.B");

    /// <summary>Checks that every required file exists before anything is written.</summary>
    /// <exception cref="FileNotFoundException">A required file is missing; the message names it.</exception>
    public static ConverterInputs Open(string inputDirectory)
    {
        string fullDirectory = Path.GetFullPath(inputDirectory);
        foreach (string relativePath in RequiredFiles)
        {
            string path = Path.Combine(fullDirectory, relativePath);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Missing input file '{relativePath}' in '{fullDirectory}'.", path);
        }

        return new ConverterInputs(fullDirectory);
    }
}
