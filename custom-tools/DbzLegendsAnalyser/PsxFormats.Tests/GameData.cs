namespace PsxFormats.Tests;

/// <summary>
/// Locates the files extracted from the game disc. They are never committed (.gitignore: data/):
/// set DBZ_LEGENDS_DATA, or keep a data/ folder (or junction) at the repository root.
/// </summary>
internal static class GameData
{
    public static string File(string relativePath)
    {
        string? root = Environment.GetEnvironmentVariable("DBZ_LEGENDS_DATA");
        if (string.IsNullOrEmpty(root))
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "data");
                if (Directory.Exists(candidate) && System.IO.File.Exists(Path.Combine(candidate, relativePath)))
                {
                    root = candidate;
                    break;
                }
            }
        }

        string path = Path.Combine(root ?? "data", relativePath);
        if (!System.IO.File.Exists(path))
            throw new FileNotFoundException(
                $"Game file {relativePath} not found. Set DBZ_LEGENDS_DATA to the extracted disc folder.", path);
        return path;
    }
}
