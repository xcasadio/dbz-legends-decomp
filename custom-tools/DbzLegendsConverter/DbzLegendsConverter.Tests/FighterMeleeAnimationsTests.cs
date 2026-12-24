using DbzLegendsConverter;
using DbzLegendsGame.Battle.Contracts;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class FighterMeleeAnimationsTests
{
    private static readonly ConverterInputs Inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);

    private static readonly Lazy<IReadOnlyList<(string File, FighterArchive Archive)>> Archives = new(() =>
    {
        byte[] vsExe = File.ReadAllBytes(Inputs.VsExePath);
        return VsExeConstants.Read(Inputs.VsExePath).FighterFiles.Distinct()
            .Select(name => (name, FighterArchiveLoader.Read(File.ReadAllBytes(Path.Combine(Inputs.InputDirectory, name)), vsExe, name)))
            .ToArray();
    });

    [Theory]
    [InlineData("strike-1", 9, "Voice0", 0)]
    [InlineData("strike-2", 9, "Voice1", 0)]
    [InlineData("launch-up", 22, "Voice3", 4)]
    [InlineData("launch-down", 22, "Voice3", 8)]
    [InlineData("launch-forward", 31, "Voice3", 0)]
    [InlineData("rush", 4, null, 0)]
    [InlineData("guard", 1, null, 0)]
    [InlineData("shoot-level", 1, null, 0)]
    [InlineData("shoot-low", 1, null, 0)]
    [InlineData("shoot-high", 1, null, 0)]
    [InlineData("stagger", 15, "Voice4", 1)]
    [InlineData("launched-up", 8, "Voice5", 1)]
    [InlineData("launched-down", 4, "Voice5", 1)]
    [InlineData("launched-away", 10, "Voice5", 1)]
    [InlineData("bounce", 53, "Cue13", 0)]
    [InlineData("getting-up", 10, null, 0)]
    [InlineData("knocked-out", 50, null, 0)]
    public void An_animation_has_the_length_and_the_sound_of_the_game(string name, int steps, string? sound, int soundStep)
    {
        FighterAnimation animation = FighterMeleeAnimations.Read(Archives.Value[0].Archive, Archives.Value[0].File).Single(item => item.Name == name);

        Assert.All(animation.Views, view => Assert.Equal(steps, view.Sum(picture => picture.Steps)));
        Assert.Equal(sound is null ? [] : [new FighterAnimationEvent(soundStep, sound)], animation.Events.Where(item => item.Name != FighterAnimationEvents.Smoke));
    }

    [Fact]
    public void Smoke_rises_at_the_three_landings_of_a_fall_only()
    {
        IReadOnlyList<FighterAnimation> animations = FighterMeleeAnimations.Read(Archives.Value[0].Archive, Archives.Value[0].File);

        Assert.Equal([("bounce", 0), ("bounce", 5), ("bounce", 12)],
            animations.SelectMany(animation => animation.Events.Where(item => item.Name == FighterAnimationEvents.Smoke).Select(item => (animation.Name, item.Step))));
    }

    // An event at the start of a loop comes back at each turn.
    [Fact]
    public void No_shout_and_no_sound_is_in_an_animation_that_loops()
        => Assert.All(FighterMeleeAnimations.Definitions.Where(definition => definition.Loops), definition => Assert.True(definition.Voice is null && definition.Cue is null));

    [Fact]
    public void Every_archive_has_the_animations_in_the_five_views()
    {
        Assert.Equal(36, Archives.Value.Count);
        foreach ((string file, FighterArchive archive) in Archives.Value)
        {
            IReadOnlyList<FighterAnimation> animations = FighterMeleeAnimations.Read(archive, file);

            Assert.Equal(FighterMeleeAnimations.Definitions.Select(definition => definition.Name), animations.Select(animation => animation.Name));
            Assert.All(animations, animation => Assert.Equal(5, animation.Views.Count));
        }
    }

    // The blows can only land while a picture that carries a segment is shown: the values of the rules rely on it.
    [Fact]
    public void The_pictures_of_the_launches_carry_their_blow_at_the_same_moment_in_every_archive()
    {
        foreach ((_, FighterArchive archive) in Archives.Value)
        {
            Assert.Equal([false, true, true, false], Blows(archive, 23));
            Assert.Equal([true, true, true, true], Blows(archive, 24));
            Assert.Equal([false, false, true, false], Blows(archive, 25));
            Assert.Equal([1, 1, 1, 1], Enumerable.Range(0, 4).Select(frame => archive.Delay(1, frame)));
            Assert.Equal([0, 0, 0, 0], Enumerable.Range(0, 4).Select(frame => archive.Delay(0, frame)));
        }

        static IEnumerable<bool> Blows(FighterArchive archive, int sequence) => archive.Sequences[0][sequence].Select(frame => frame.HitSegments != 0);
    }
}
