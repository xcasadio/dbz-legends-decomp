namespace DbzLegendsGame.Battle;

/// <summary>The parts of an attack.</summary>
public enum AttackPhase
{
    None,

    /// <summary>The fighter steps back first.</summary>
    Windup,

    /// <summary>The fighter comes to its opponent.</summary>
    Approach,
    Strike,
}

/// <summary>How far a fighter is in its attack, to show it.</summary>
/// <param name="IsSecondStrike">Which of its two strikes the fighter does.</param>
/// <param name="IsCounter">It answers a launch.</param>
/// <param name="IsAssist">The fighter was called by its teammate.</param>
/// <param name="HasJoined">The fighter reached the place it strikes from.</param>
public readonly record struct AttackProgress(
    AttackPhase Phase, bool IsSecondStrike = false, bool IsCounter = false, bool IsAssist = false, bool HasJoined = false);
