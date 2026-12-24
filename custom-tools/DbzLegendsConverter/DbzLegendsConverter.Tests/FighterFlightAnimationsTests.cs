using DbzLegendsConverter;
using DbzLegendsGame.Battle.Contracts;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class FighterFlightAnimationsTests
{
    private static readonly ConverterInputs Inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);

    private static readonly Lazy<IReadOnlyList<FighterSource>> Fighters =
        new(() => FighterSource.ReadAll(Inputs, VsExeConstants.Read(Inputs.VsExePath)));

    // The image numbers of the archives, and the steps of each picture: those seen in the emulator (GKN), except the first
    // picture of the steep flight, which the game skips, and the way back, which the game plays twice faster in the air.
    public static TheoryData<string, bool, int[], int[]> Expected => new()
    {
        { "forward-start", false, new[] { 4 }, new[] { 2 } },
        { "forward", true, new[] { 5, 6 }, new[] { 1, 1 } },
        { "forward-steep", false, new[] { 2, 3, 3 }, new[] { 1, 1, 1 } },
        { "back-start", false, new[] { 7 }, new[] { 2 } },
        { "back", true, new[] { 8, 9 }, new[] { 4, 4 } },
        { "charge-start", false, new[] { 21 }, new[] { 1 } },
        { "charge", true, new[] { 22, 23 }, new[] { 1, 1 } },
        { "exhausted", true, new[] { 18, 19 }, new[] { 3, 3 } },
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

    // The effect of the dust starts at each step of the loops (0x801023E0, 0x801026BC); the attacks and the dash choose in the game.
    [Fact]
    public void A_flight_forward_or_back_raises_dust_at_each_step_of_its_loop()
    {
        foreach (FighterAnimation animation in Fighters.Value[0].Animations.Where(animation => Expected.Any(row => (string)row[0] == animation.Name)))
        {
            int steps = animation.Name is "forward" or "back" ? animation.Views[0].Sum(picture => picture.Steps) : 0;
            Assert.Equal(Enumerable.Range(0, steps).Select(step => new FighterAnimationEvent(step, FighterAnimationEvents.Dust)), animation.Events);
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
