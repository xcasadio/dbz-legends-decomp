namespace DbzLegendsConverter;

/// <summary>The files the converter reads from the folder of files extracted from the disc.</summary>
public sealed class ConverterInputs
{
    public const string TitleExe = "TITLE.EXE";
    public const string SelectExe = "SELECT.EXE";
    public const string BootExe = "SLPS_003.55";
    public static readonly string TitleB = Path.Combine("SUB", "TITLE.B");
    public static readonly string UsagiB = Path.Combine("SUB", "USAGI.B");

    public static readonly IReadOnlyList<string> RequiredFiles = new[] { TitleExe, TitleB, SelectExe, BootExe, UsagiB };

    private ConverterInputs(string inputDirectory)
    {
        InputDirectory = inputDirectory;
    }

    public string InputDirectory { get; }

    public string TitleExePath => Path.Combine(InputDirectory, TitleExe);

    public string TitleBPath => Path.Combine(InputDirectory, TitleB);

    public string SelectExePath => Path.Combine(InputDirectory, SelectExe);

    public string BootExePath => Path.Combine(InputDirectory, BootExe);

    public string UsagiBPath => Path.Combine(InputDirectory, UsagiB);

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
