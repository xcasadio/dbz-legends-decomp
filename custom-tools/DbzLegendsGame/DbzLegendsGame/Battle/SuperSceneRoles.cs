namespace DbzLegendsGame.Battle;

/// <summary>What the cutscene of a super attack asks of the game: who plays its roles, and what they show.</summary>
public static class SuperSceneRoles
{
    /// <summary>The middle of the scene: every place is relative to it.</summary>
    public const string Stage = "stage";
    public const string Attacker = "attacker";
    public const string Target = "target";

    /// <summary>The event at the end of the scene: its last picture stays a little longer, for the game to fade it out.</summary>
    public const string EndEvent = "scene-over";

    private const string AnimationPrefix = "show-";

    /// <summary>The name of the cutscene of a scene.</summary>
    public static string CutsceneName(int scene) => $"super-scene-{scene:D2}";

    /// <summary>The name of the track that places a role.</summary>
    public static string TrackName(int scene, string role) => $"{CutsceneName(scene)}-{role}";

    /// <summary>The event that makes a role show an animation; the text of the event is the name of the animation, without the
    /// code of the fighter.</summary>
    public static string AnimationEvent(string role) => AnimationPrefix + role;

    /// <summary>The role of such an event, or null for another one.</summary>
    public static string? RoleOf(string eventName)
    {
        ArgumentNullException.ThrowIfNull(eventName);
        return eventName.StartsWith(AnimationPrefix, StringComparison.Ordinal) ? eventName[AnimationPrefix.Length..] : null;
    }
}
