using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class FighterFlightAnimationsTests
{
    private static readonly ConverterInputs Inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);

    private static readonly Lazy<IReadOnlyList<FighterSource>> Fighters =
        new(() => FighterSource.ReadAll(Inputs, VsExeConstants.Read(Inputs.VsExePath)));

    // The steps of each picture seen in the emulator (GKN), and the image numbers of its archive.
    public static TheoryData<string, bool, int[], int[]> Expected => new()
    {
        { "forward-start", false, new[] { 4 }, new[] { 2 } },
        { "forward", true, new[] { 5, 6 }, new[] { 1, 1 } },
        { "forward-steep", false, new[] { 3 }, new[] { 2 } },
        { "back-start", false, new[] { 7 }, new[] { 2 } },
        { "back-ground", true, new[] { 8, 9 }, new[] { 4, 4 } },
        { "back-air", true, new[] { 8, 9 }, new[] { 2, 2 } },
        { "charge-start", false, new[] { 21 }, new[] { 1 } },
        { "charge", true, new[] { 22, 23 }, new[] { 1, 1 } },
        { "exhausted", true, new[] { 18, 19 }, new[] { 3, 3 } },
        { "sequence-15", true, new[] { 20, 21 }, new[] { 1, 1 } },
    };

    [Theory]
    [MemberData(nameof(Expected))]
    public void Each_flight_animation_has_the_pictures_and_the_rhythm_of_the_game_for_the_36_archives(
        string name, bool loops, int[] images, int[] steps)
    {
        Assert.Equal(36, Fighters.Value.Count);
        foreach (FighterSource fighter in Fighters.Value)
        {
            FighterAnimation animation = fighter.Animations.Single(animation => animation.Name == name);

            Assert.Equal(loops, animation.Loops);
            Assert.Equal(5, animation.Views.Count);
            Assert.All(animation.Views, view => Assert.Equal(images, view.Select(picture => picture.Frame.Image)));
            Assert.All(animation.Views, view => Assert.Equal(steps, view.Select(picture => picture.Steps)));
        }
    }

    [Fact]
    public void The_expected_animations_are_all_the_definitions()
        => Assert.Equal(Expected.Select(row => (string)row[0]), FighterFlightAnimations.Definitions.Select(definition => definition.Name));

    [Fact]
    public void Another_animation_stream_is_refused_with_its_address()
    {
        byte[] file = File.ReadAllBytes(Inputs.VsExePath);
        // The sequence of "forward" @ 0x801023BC, file offset 0x800 + address - 0x80020000.
        const int offset = 0xE2BBC;
        Assert.Equal(5, file[offset]);
        file[offset] = 7;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-streams-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => FighterFlightAnimations.CheckStreams(modified));
            Assert.Contains("0x801023BC holds 0x07, expected 0x05", exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }
}
