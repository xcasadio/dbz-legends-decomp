using DbzLegendsGame.Battle;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The animations of the fighters in the super attack scenes. A scene shows the sequences of the archive by their numbers; those
/// a fight already has keep their name. The others were read in the scenes themselves, step by step.
/// </summary>
public static class SuperSceneAnimations
{
    public static readonly IReadOnlyList<FighterMeleeAnimations.Definition> Definitions =
    [
        // State 0x2E: the attacker gathers its strength.
        new(SuperSceneAnimationNames.Gather, FighterMeleeAnimations.Of(0x1A, (0, 1), (1, 1)), Loops: true),
        // State 0x2F: it lets it go.
        new(SuperSceneAnimationNames.Release, FighterMeleeAnimations.Of(0x1B, (0, 1), (1, 1), (2, 1)), Loops: true),
    ];

    private static readonly Dictionary<int, string> BySequence = new()
    {
        [0x00] = FighterAnimator.IdleOnGround,
        [0x01] = FighterAnimator.IdleInAir,
        [0x0E] = FighterAnimator.Exhausted,
        [0x11] = FighterMeleeAnimationNames.Stagger,
        [0x1A] = SuperSceneAnimationNames.Gather,
        [0x1B] = SuperSceneAnimationNames.Release,
    };

    /// <summary>The animations an archive has all the pictures of: a fighter that plays none of these scenes may have fewer.</summary>
    public static IReadOnlyList<FighterAnimation> Read(FighterArchive archive, string file)
    {
        ArgumentNullException.ThrowIfNull(archive);
        return FighterMeleeAnimations.Read(archive, file, Definitions.Where(definition => definition.Pictures.All(picture =>
            archive.Sequences.All(view => picture.Sequence < view.Count && picture.Number < view[picture.Sequence].Count))).ToArray());
    }

    /// <summary>The animation of a sequence of the archive, or null when no scene of the project shows it yet.</summary>
    public static string? NameOf(int sequence) => BySequence.GetValueOrDefault(sequence);
}
