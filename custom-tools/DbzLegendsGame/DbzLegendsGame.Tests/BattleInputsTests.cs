using CasaEngine.Engine.Input;
using CasaEngine.Framework.Input;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>What the two players press in a battle.</summary>
public sealed class BattleInputsTests
{
    [Theory]
    [InlineData(BattleController.Player1, BattleController.Player2, true, false, PlayerIndex.Two)]
    [InlineData(BattleController.Player1, BattleController.Player2, true, true, PlayerIndex.One)]
    [InlineData(BattleController.Player1, BattleController.Player2, false, false, PlayerIndex.One)]
    [InlineData(BattleController.Player1, BattleController.Ai, true, false, PlayerIndex.One)]
    [InlineData(BattleController.Ai, BattleController.Ai, true, false, PlayerIndex.One)]
    public void Player_2_has_the_keyboard_only_against_a_player_1_with_the_only_gamepad(
        BattleController first, BattleController second, bool isFirstConnected, bool isSecondConnected, PlayerIndex owner)
        => Assert.Equal(owner, BattleKeyboard.OwnerFor(BattleValues.Battle(first: first, second: second),
            player => player == PlayerIndex.One ? isFirstConnected : isSecondConnected));

    [Fact]
    public void The_other_player_loses_its_keys_for_the_battle_only()
    {
        Dictionary<(PlayerIndex, string), InputMapping> actions = new[] { PlayerIndex.One, PlayerIndex.Two }
            .SelectMany(player => BattleActions.All.Select(name => (player, name)))
            .ToDictionary(key => key, _ => new InputMapping { KeyButton = new KeyButton(Buttons.A), AlternativeKeyButton = new KeyButton(Keys.D) });
        Keys KeyOf(PlayerIndex player) => Assert.Single(BattleActions.All.Select(name => actions[(player, name)].AlternativeKeyButton.Key).Distinct());

        var keyboard = new BattleKeyboard((player, name) => actions[(player, name)], PlayerIndex.Two);
        Assert.Equal((Keys.None, Keys.D), (KeyOf(PlayerIndex.One), KeyOf(PlayerIndex.Two)));
        Assert.All(actions.Values, action => Assert.Equal(Buttons.A, action.KeyButton.GamePadButton));

        keyboard.Dispose();
        Assert.Equal((Keys.D, Keys.D), (KeyOf(PlayerIndex.One), KeyOf(PlayerIndex.Two)));
    }

    [Theory]
    [InlineData(BattleActions.LeftTeamNext, 1, 0)]
    [InlineData(BattleActions.LeftTeamPrevious, -1, 0)]
    [InlineData(BattleActions.RightTeamNext, 0, 1)]
    [InlineData(BattleActions.RightTeamPrevious, 0, -1)]
    [InlineData(BattleActions.Start, 0, 0)]
    public void The_buttons_of_a_side_choose_in_the_team_of_this_side(string pressed, int left, int right)
    {
        var pad = new BattlePad(_ => false, name => name == pressed, () => Vector3.UnitX);
        Assert.Equal((left, right), (pad.StepOf(BattleSide.Team1), pad.StepOf(BattleSide.Team2)));
        Assert.Equal(pressed == BattleActions.Start, pad.IsStartPressed);
    }
}
