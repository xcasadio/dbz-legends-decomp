using DbzLegendsGame;

namespace DbzLegendsConverter;

/// <summary>The gameplay assembly of the generated project: the one the converter was built with.</summary>
public static class GameplayAssembly
{
    public static readonly string FileName = Path.GetFileName(Source);

    private static string Source => typeof(GamePlugin).Assembly.Location;

    /// <summary>Copies the assembly next to the project file, with its symbols.</summary>
    public static void CopyTo(string projectDirectory)
    {
        File.Copy(Source, Path.Combine(projectDirectory, FileName), overwrite: true);
        string symbols = Path.ChangeExtension(Source, ".pdb");
        if (File.Exists(symbols))
            File.Copy(symbols, Path.Combine(projectDirectory, Path.GetFileName(symbols)), overwrite: true);
    }
}
