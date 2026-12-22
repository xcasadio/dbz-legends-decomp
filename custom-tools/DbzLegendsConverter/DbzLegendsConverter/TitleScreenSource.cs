using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The title screen data of SUB\TITLE.B, read with the shared reader <see cref="TitleBLoader"/> (the one the
/// TITLE.B viewer uses) and checked against the layout the converter relies on.
/// </summary>
public sealed class TitleScreenSource
{
    public const int ExpectedLoadEntryCount = 6;
    public const int ExpectedGroupCount = 5;

    private TitleScreenSource(
        IReadOnlyList<TitleBLoadEntry> loadEntries,
        IReadOnlyList<TitleBSpriteGroup> groups,
        IReadOnlyList<TitleBAtlas> atlases)
    {
        LoadEntries = loadEntries;
        Groups = groups;
        Atlases = atlases;
    }

    public IReadOnlyList<TitleBLoadEntry> LoadEntries { get; }

    public IReadOnlyList<TitleBSpriteGroup> Groups { get; }

    /// <summary>The decoded images, in <see cref="TitleBLoader.AtlasEntryPairs"/> order, with the console's transparency
    /// rule: a texel whose CLUT colour is 0x0000 is transparent.</summary>
    public IReadOnlyList<TitleBAtlas> Atlases { get; }

    /// <exception cref="InvalidDataException">The file does not have the expected layout; the message says what differs.</exception>
    public static TitleScreenSource Read(string titleBPath)
    {
        byte[] file = File.ReadAllBytes(titleBPath);

        IReadOnlyList<TitleBLoadEntry> entries = TitleBLoader.ReadLoadEntries(file);
        if (entries.Count != ExpectedLoadEntryCount)
            throw new InvalidDataException($"'{titleBPath}': {entries.Count} load-script entries, expected {ExpectedLoadEntryCount}.");

        var atlases = new List<TitleBAtlas>(TitleBLoader.AtlasEntryPairs.Count);
        foreach ((int imageIndex, int clutIndex) in TitleBLoader.AtlasEntryPairs)
        {
            TitleBAtlas atlas = TitleBLoader.DecodeAtlas(file, entries, imageIndex, clutIndex, hardwareTransparency: true)
                ?? throw new InvalidDataException($"'{titleBPath}': load-script entries {imageIndex} and {clutIndex} are not an image and its CLUT.");
            atlases.Add(atlas);
        }

        IReadOnlyList<TitleBSpriteGroup> groups = TitleBLoader.ReadSpriteGroups(file, entries);
        if (groups.Count != ExpectedGroupCount)
            throw new InvalidDataException($"'{titleBPath}': {groups.Count} sprite groups, expected {ExpectedGroupCount}.");

        foreach (TitleBSpriteGroup group in groups)
        {
            for (int spriteIndex = 0; spriteIndex < group.Sprites.Count; spriteIndex++)
            {
                if (!TitleBLoader.TryResolveSprite(group.Sprites[spriteIndex], atlases, out _))
                    throw new InvalidDataException($"'{titleBPath}': group {group.Index} sprite {spriteIndex} is in none of the decoded images.");
            }
        }

        return new TitleScreenSource(entries, groups, atlases);
    }
}
