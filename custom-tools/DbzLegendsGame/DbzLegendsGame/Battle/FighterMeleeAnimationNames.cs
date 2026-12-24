namespace DbzLegendsGame.Battle;

/// <summary>The ends of the names the converter gives the animations of the melee, after the code of the fighter.</summary>
public static class FighterMeleeAnimationNames
{
    public const string FirstStrike = "strike-1";
    public const string SecondStrike = "strike-2";
    public const string LaunchUp = "launch-up";
    public const string LaunchDown = "launch-down";
    public const string LaunchForward = "launch-forward";
    public const string Rush = "rush";
    public const string Guard = "guard";

    /// <summary>The fighter loads and fires its ki blasts, for each aim.</summary>
    public const string ShootLevel = "shoot-level";
    public const string ShootLow = "shoot-low";
    public const string ShootHigh = "shoot-high";
    public const string Stagger = "stagger";
    public const string LaunchedUp = "launched-up";
    public const string LaunchedDown = "launched-down";
    public const string LaunchedAway = "launched-away";

    /// <summary>The bounces on the ground, then the fighter lies.</summary>
    public const string Bounce = "bounce";
    public const string GettingUp = "getting-up";
    public const string KnockedOut = "knocked-out";
}
