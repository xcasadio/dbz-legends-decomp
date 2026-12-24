namespace DbzLegendsGame.Battle;

/// <summary>The actions of a player in a battle, as the converter names them in <c>game-input.buttonsMapping</c>.</summary>
public static class BattleActions
{
    public const string Start = "start";

    /// <summary>The two buttons on the left, for the team on the left of the screen.</summary>
    public const string LeftTeamNext = "character-next";
    public const string LeftTeamPrevious = "character-previous";

    /// <summary>The two buttons on the right, for the team on the right of the screen.</summary>
    public const string RightTeamNext = "target-next";
    public const string RightTeamPrevious = "target-previous";

    /// <summary>All of them. Each one also has a key of the keyboard.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Start, LeftTeamNext, LeftTeamPrevious, RightTeamNext, RightTeamPrevious,
        PlayerOrderSource.ForwardAction, PlayerOrderSource.BackAction, PlayerOrderSource.LeftAction, PlayerOrderSource.RightAction, PlayerOrderSource.PowerAction,
        PlayerOrderSource.GuardAction, PlayerOrderSource.ShootAction, PlayerOrderSource.AttackAction, "change-view",
    ];
}
