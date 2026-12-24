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

    /// <summary>What starts the names of the animations that only the scenes show, after the code of the fighter.</summary>
    public const string AnimationPrefix = "super-";

    private const string AnimationEventPrefix = "show-", ShoutEventPrefix = "shout-";

    /// <summary>The name of the cutscene of a scene.</summary>
    public static string CutsceneName(int scene) => $"super-scene-{scene:D2}";

    /// <summary>The name of the track that places a role.</summary>
    public static string TrackName(int scene, string role) => $"{CutsceneName(scene)}-{role}";

    /// <summary>The event that makes a role show an animation; the text of the event is the name of the animation, without the
    /// code of the fighter.</summary>
    public static string AnimationEvent(string role) => AnimationEventPrefix + role;

    /// <summary>The event that makes a role shout; the text of the event is the number of the shout.</summary>
    public static string ShoutEvent(string role) => ShoutEventPrefix + role;

    /// <summary>The role of an event that shows an animation, or null for another one.</summary>
    public static string? RoleOf(string eventName) => After(AnimationEventPrefix, eventName);

    /// <summary>The role of an event that makes it shout, or null for another one.</summary>
    public static string? ShouterOf(string eventName) => After(ShoutEventPrefix, eventName);

    private static string? After(string prefix, string eventName)
    {
        ArgumentNullException.ThrowIfNull(eventName);
        return eventName.StartsWith(prefix, StringComparison.Ordinal) ? eventName[prefix.Length..] : null;
    }
}
