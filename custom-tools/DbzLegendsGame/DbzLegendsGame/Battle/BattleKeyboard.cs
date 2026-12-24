using CasaEngine.Engine.Input;
using CasaEngine.Framework.Input;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// Gives the keyboard to one player for a battle. The rule is the one of the menus (<see cref="Menus.MenuInput"/>): player 2 has
/// it only against a player 1 with a gamepad, and without one of its own.
/// </summary>
public sealed class BattleKeyboard : IDisposable
{
    private readonly List<(InputMapping Action, KeyButton Key)> _removed = [];

    /// <param name="find">The action of a player.</param>
    /// <param name="owner">The player that has the keyboard.</param>
    public BattleKeyboard(Func<PlayerIndex, string, InputMapping> find, PlayerIndex owner)
    {
        ArgumentNullException.ThrowIfNull(find);
        PlayerIndex other = owner == PlayerIndex.One ? PlayerIndex.Two : PlayerIndex.One;
        foreach (string name in BattleActions.All)
        {
            InputMapping action = find(other, name);
            _removed.Add((action, action.AlternativeKeyButton));
            action.AlternativeKeyButton = new KeyButton();
        }
    }

    /// <param name="isGamePadConnected">Whether the gamepad of a player is connected now.</param>
    public static PlayerIndex OwnerFor(BattleConfiguration configuration, Func<PlayerIndex, bool> isGamePadConnected)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(isGamePadConnected);
        bool isForTwo = configuration.Team1.Controller != BattleController.Ai && configuration.Team2.Controller != BattleController.Ai;
        return isForTwo && isGamePadConnected(PlayerIndex.One) && !isGamePadConnected(PlayerIndex.Two) ? PlayerIndex.Two : PlayerIndex.One;
    }

    /// <summary>Gives the keys back: the next battle can have another owner.</summary>
    public void Dispose()
    {
        foreach ((InputMapping action, KeyButton key) in _removed)
            action.AlternativeKeyButton = key;
        _removed.Clear();
    }
}
