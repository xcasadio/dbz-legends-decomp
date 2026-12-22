using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class TitleBLoaderTests
{
    private static byte[] ReadTitleB() => File.ReadAllBytes(GameData.File(Path.Combine("SUB", "TITLE.B")));

    [Fact]
    public void The_load_script_has_six_entries_three_images_and_three_cluts()
    {
        IReadOnlyList<TitleBLoadEntry> entries = TitleBLoader.ReadLoadEntries(ReadTitleB());

        Assert.Equal(6, entries.Count);
        foreach ((int imageIndex, int clutIndex) in TitleBLoader.AtlasEntryPairs)
        {
            Assert.False(entries[imageIndex].IsClut);
            Assert.True(entries[clutIndex].IsClut);
        }
    }

    // Sprite counts per group, as the TITLE.B viewer lists them before and after the reader moved to PsxFormats.
    [Fact]
    public void The_five_sprite_groups_hold_one_one_four_four_and_one_sprites()
    {
        byte[] file = ReadTitleB();

        IReadOnlyList<TitleBSpriteGroup> groups = TitleBLoader.ReadSpriteGroups(file, TitleBLoader.ReadLoadEntries(file));

        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, groups.Select(group => group.Index));
        Assert.Equal(new[] { 1, 1, 4, 4, 1 }, groups.Select(group => group.Sprites.Count));
    }

    [Fact]
    public void Every_sprite_resolves_to_an_atlas()
    {
        byte[] file = ReadTitleB();
        IReadOnlyList<TitleBLoadEntry> entries = TitleBLoader.ReadLoadEntries(file);
        var atlases = TitleBLoader.AtlasEntryPairs
            .Select(pair => TitleBLoader.DecodeAtlas(file, entries, pair.ImageIndex, pair.ClutIndex)!)
            .ToList();

        foreach (TitleBSpriteGroup group in TitleBLoader.ReadSpriteGroups(file, entries))
        {
            foreach (TitleBSprite sprite in group.Sprites)
                Assert.True(TitleBLoader.TryResolveSprite(sprite, atlases, out _), $"group {group.Index} sprite {sprite}");
        }
    }
}
