using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Menus;

/// <summary>The three rows of the choice of the VS mode, from top to bottom.</summary>
public enum VsMode
{
    PlayerVsPlayer,
    PlayerVsAi,
    AiVsAi,
}

public static class VsModes
{
    /// <summary>Who directs a team. The mode says nothing else to the battle.</summary>
    public static BattleController ControllerOf(this VsMode mode, BattleSide side) => (mode, side) switch
    {
        (VsMode.PlayerVsPlayer or VsMode.PlayerVsAi, BattleSide.Team1) => BattleController.Player1,
        (VsMode.PlayerVsPlayer, BattleSide.Team2) => BattleController.Player2,
        (VsMode.PlayerVsAi, BattleSide.Team2) or (VsMode.AiVsAi, BattleSide.Team1 or BattleSide.Team2) => BattleController.Ai,
        _ => throw new ArgumentException($"There is no VS mode {mode} with a {side}."),
    };
}
