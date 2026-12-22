using DbzLegendsConverter;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class TitleScreenSourceTests
{
    // The converter and the TITLE.B viewer read the file through the same TitleBLoader: same entries, same groups.
    [Fact]
    public void The_converter_reads_the_viewer_entries_and_groups()
    {
        string path = GameData.File(ConverterInputs.TitleB);
        byte[] file = File.ReadAllBytes(path);
        IReadOnlyList<TitleBLoadEntry> viewerEntries = TitleBLoader.ReadLoadEntries(file);
        IReadOnlyList<TitleBSpriteGroup> viewerGroups = TitleBLoader.ReadSpriteGroups(file, viewerEntries);

        TitleScreenSource source = TitleScreenSource.Read(path);

        Assert.Equal(viewerEntries, source.LoadEntries);
        Assert.Equal(TitleScreenSource.ExpectedLoadEntryCount, source.LoadEntries.Count);
        Assert.Equal(TitleScreenSource.ExpectedGroupCount, source.Groups.Count);
        for (int i = 0; i < viewerGroups.Count; i++)
        {
            Assert.Equal(viewerGroups[i].Index, source.Groups[i].Index);
            Assert.Equal(viewerGroups[i].Sprites, source.Groups[i].Sprites);
        }
    }

    [Fact]
    public void A_truncated_file_is_refused_with_the_reason()
    {
        string truncated = Path.Combine(Path.GetTempPath(), $"TITLE-truncated-{Guid.NewGuid():N}.B");
        File.WriteAllBytes(truncated, File.ReadAllBytes(GameData.File(ConverterInputs.TitleB))[..64]);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => TitleScreenSource.Read(truncated));
            Assert.Contains(truncated, exception.Message);
        }
        finally
        {
            File.Delete(truncated);
        }
    }
}
