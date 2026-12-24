using CasaEngine.Framework.Input;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>What a player presses in a battle.</summary>
/// <param name="isPressed">Whether an action is held in this frame.</param>
/// <param name="isJustPressed">Whether its press started in this frame.</param>
public sealed class BattlePad(Func<string, bool> isPressed, Func<string, bool> isJustPressed)
{
    public BattlePad(PlayerInput input)
        : this((input ?? throw new ArgumentNullException(nameof(input))).IsActionPressed, input.IsActionJustPressed)
    {
    }

    /// <summary>The orders of the player for its active fighter.</summary>
    public PlayerOrderSource Orders { get; } = new(isPressed, isJustPressed);

    public bool IsStartPressed => isJustPressed(BattleActions.Start);

    /// <summary>What the player asks a team: 1 for the next fighter, -1 for the previous one, 0 for nothing (0x80057064).</summary>
    public int StepOf(BattleSide side)
    {
        (string next, string previous) = side == BattleSide.Team1
            ? (BattleActions.LeftTeamNext, BattleActions.LeftTeamPrevious)
            : (BattleActions.RightTeamNext, BattleActions.RightTeamPrevious);
        return isJustPressed(next) ? 1 : isJustPressed(previous) ? -1 : 0;
    }
}
