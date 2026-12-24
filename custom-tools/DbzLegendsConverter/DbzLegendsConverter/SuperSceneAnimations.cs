using DbzLegendsGame.Battle;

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

    /// <summary>The archives of those who attack in a scene of the project: only they show these animations.</summary>
    public static IReadOnlySet<string> Users(VsExeConstants constants, SuperSceneConstants scenes)
    {
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(scenes);
        return Enumerable.Range(1, SuperSceneConstants.CharacterCount)
            .Where(character => scenes.CharacterScenes[character - 1].Any(SuperSceneSource.Written.Contains))
            .Select(character => constants.FighterFiles[character - 1]).ToHashSet();
    }

    /// <summary>The animation of a sequence of the archive, or null when no scene of the project shows it yet.</summary>
    public static string? NameOf(int sequence) => BySequence.GetValueOrDefault(sequence);
}
