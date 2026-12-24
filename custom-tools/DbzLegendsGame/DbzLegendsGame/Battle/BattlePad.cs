using CasaEngine.Framework.Input;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>What a player presses in a battle.</summary>
/// <param name="isPressed">Whether an action is held in this frame.</param>
/// <param name="isJustPressed">Whether its press started in this frame.</param>
/// <param name="right">The right of the screen in the world.</param>
public sealed class BattlePad(Func<string, bool> isPressed, Func<string, bool> isJustPressed, Func<Vector3> right)
{
    /// <param name="camera">What the player sees: "left" and "right" are those of the screen.</param>
    public BattlePad(PlayerInput input, CameraComponent camera)
        : this((input ?? throw new ArgumentNullException(nameof(input))).IsActionPressed, input.IsActionJustPressed, () => PlayerOrderSource.RightOf(camera))
    {
        ArgumentNullException.ThrowIfNull(camera);
    }

    /// <summary>The orders of the player for its active fighter.</summary>
    public PlayerOrderSource Orders { get; } = new(isPressed, isJustPressed, right);

    public bool IsStartHeld => isPressed(BattleActions.Start);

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
