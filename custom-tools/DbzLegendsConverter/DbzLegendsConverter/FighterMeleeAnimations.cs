using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The animations of the blows and of the reactions, the same for every fighter: the pictures and their steps, read in the
/// animation streams of VS.EXE (<see cref="FighterMeleeStreams"/>). An attack starts here when the fighter strikes: it comes
/// to its opponent with the animations of the flight.
/// </summary>
public static class FighterMeleeAnimations
{
    /// <param name="Sequence">The number of the sequence in the archive.</param>
    /// <param name="Picture">The picture of the sequence.</param>
    public readonly record struct Picture(int Sequence, int Number, int Steps);

    /// <param name="Voice">The shout of the fighter, or null.</param>
    /// <param name="VoiceStep">When it comes, in steps from the start.</param>
    /// <param name="Cue">The common sound it starts with, or null.</param>
    public sealed record Definition(string Name, IReadOnlyList<Picture> Pictures, bool Loops = false, int? Voice = null, int VoiceStep = 0, int? Cue = null)
    {
        /// <summary>When smoke rises from the ground, in steps from the start.</summary>
        public IReadOnlyList<int> SmokeSteps { get; init; } = [];
    }

    public static readonly IReadOnlyList<Definition> Definitions =
    [
        // States 0x13 and 0x14: two pictures of two steps, again and again for 9 steps. The fighter then waits as at rest.
        new(FighterMeleeAnimationNames.FirstStrike, Of(8, (0, 2), (1, 2), (0, 2), (1, 2), (0, 1)), Voice: 0),
        new(FighterMeleeAnimationNames.SecondStrike, Of(9, (0, 2), (1, 2), (0, 2), (1, 2), (0, 1)), Voice: 1),
        // State 0x26: from its step 4. It moves on from the step 8, every two steps.
        new(FighterMeleeAnimationNames.LaunchUp, Of(23, (0, 6), (1, 2), (2, 2), (3, 12)), Voice: 3, VoiceStep: 4),
        // State 0x27: from its step 3. It moves on from the step 11, at each step.
        new(FighterMeleeAnimationNames.LaunchDown, Of(24, (0, 9), (1, 1), (2, 1), (3, 11)), Voice: 3, VoiceStep: 8),
        // State 0x28: from its step 10. It moves on from the step 20, at each step, before the picture is shown.
        new(FighterMeleeAnimationNames.LaunchForward, Of(25, (0, 10), (1, 1), (2, 1), (3, 19)), Voice: 3),
        // States 0x23 to 0x25: one of the two strikes, then the other one, every two steps.
        new(FighterMeleeAnimationNames.Rush, [.. Of(8, (0, 1), (1, 1)), .. Of(9, (0, 1), (1, 1))], Loops: true),
        // State 0x17.
        new(FighterMeleeAnimationNames.Guard, Of(13, (0, 1)), Loops: true),
        // State 0x21: one picture while the fighter loads and fires its ki blasts, chosen again by the aim every 3 steps
        // (0x80104C80, 0x80104CC4, 0x80104CF8).
        new(FighterMeleeAnimationNames.ShootLevel, Of(10, (0, 1)), Loops: true),
        new(FighterMeleeAnimationNames.ShootLow, Of(11, (0, 1)), Loops: true),
        new(FighterMeleeAnimationNames.ShootHigh, Of(12, (0, 1)), Loops: true),
        // State 0x16: it moves on once, at the step 3.
        new(FighterMeleeAnimationNames.Stagger, Of(17, (0, 3), (1, 12)), Voice: 4, VoiceStep: 1),
        // States 0x18 to 0x1A.
        new(FighterMeleeAnimationNames.LaunchedUp, Of(20, (0, 8)), Voice: 5, VoiceStep: 1),
        new(FighterMeleeAnimationNames.LaunchedDown, Of(21, (0, 4)), Voice: 5, VoiceStep: 1),
        new(FighterMeleeAnimationNames.LaunchedAway, Of(22, (0, 1), (1, 1), (2, 8)), Voice: 5, VoiceStep: 1),
        // State 0x19 on the ground: a picture on the way up, one on the way down and one at rest, for bounces of 5 and 7 steps.
        // The sound comes at the first landing only (0x80103944), the smoke at the three (0x8010394C, 0x801039C0, 0x801039E4).
        new(FighterMeleeAnimationNames.Bounce, Of(18, (0, 2), (1, 3), (0, 3), (1, 4), (2, 41)), Cue: BattleCues.Bounce) { SmokeSteps = [0, 5, 12] },
        // State 0x1F: it moves on from the step 3, at each step.
        new(FighterMeleeAnimationNames.GettingUp, Of(19, (0, 2), (1, 1), (2, 1), (3, 6))),
        // State 0x22.
        new(FighterMeleeAnimationNames.KnockedOut, Of(18, (0, 2), (1, 2), (2, 46))),
    ];

    /// <summary>The pictures of an archive for each definition.</summary>
    /// <exception cref="InvalidDataException">The archive uses other streams, or a sequence is too short; the message names
    /// <paramref name="file"/>.</exception>
    public static IReadOnlyList<FighterAnimation> Read(FighterArchive archive, string file)
    {
        ArgumentNullException.ThrowIfNull(archive);
        FighterMeleeStreams.Check(archive, file);
        return Read(archive, file, Definitions);
    }

    internal static IReadOnlyList<FighterAnimation> Read(FighterArchive archive, string file, IReadOnlyList<Definition> definitions)
        => definitions
            .Select(definition => new FighterAnimation(
                definition.Name,
                Enumerable.Range(0, FighterArchiveLoader.ViewCount).Select(view => ReadView(archive, file, definition, view)).ToArray(),
                definition.Loops)
            {
                Events = EventsOf(definition).ToArray(),
            })
            .ToArray();

    private static IEnumerable<FighterAnimationEvent> EventsOf(Definition definition)
    {
        if (definition.Cue is { } cue)
            yield return new FighterAnimationEvent(0, BattleCues.AnimationEvent(cue));
        if (definition.Voice is { } voice)
            yield return new FighterAnimationEvent(definition.VoiceStep, FighterAnimationEvents.Voice(voice));
        foreach (int step in definition.SmokeSteps)
            yield return new FighterAnimationEvent(step, FighterAnimationEvents.Smoke);
    }

    internal static Picture[] Of(int sequence, params (int Number, int Steps)[] pictures)
        => pictures.Select(picture => new Picture(sequence, picture.Number, picture.Steps)).ToArray();

    private static FighterPicture[] ReadView(FighterArchive archive, string file, Definition definition, int view)
        => definition.Pictures.Select(picture =>
        {
            IReadOnlyList<FighterFrame> frames = archive.Sequences[view][picture.Sequence];
            if (picture.Number >= frames.Count)
                throw new InvalidDataException(
                    $"'{file}': '{definition.Name}' needs the picture {picture.Number} of the sequence {picture.Sequence}, which has {frames.Count} in view {view}.");

            FighterFrame frame = frames[picture.Number];
            return new FighterPicture(view, frame, archive.Group(frame.Group), archive.DecodeImage(view, frame), picture.Steps);
        }).ToArray();
}
