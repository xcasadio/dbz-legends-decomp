using CasaEngine.Framework.Input;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Menus;

/// <summary>
/// Reads what each player asks in the choice of the teams. The keyboard is for the first of the players that has no gamepad, or
/// for player 1 when they all have one.
/// </summary>
public sealed class MenuInput
{
    private readonly Func<PlayerIndex, string, InputMapping> _find;
    private readonly Func<PlayerIndex, bool> _isGamePadConnected;

    /// <param name="find">The action of a player.</param>
    /// <param name="isGamePadConnected">Whether the gamepad of a player is connected now.</param>
    public MenuInput(Func<PlayerIndex, string, InputMapping> find, Func<PlayerIndex, bool> isGamePadConnected)
    {
        ArgumentNullException.ThrowIfNull(find);
        ArgumentNullException.ThrowIfNull(isGamePadConnected);
        _find = find;
        _isGamePadConnected = isGamePadConnected;
    }

    public MenuInput(InputComponent input)
        : this(Finder((input ?? throw new ArgumentNullException(nameof(input))).PlayerInputMappings), input.GamePadManager.IsGamePadConnected)
    {
    }

    /// <summary>Reads both players for this update.</summary>
    /// <param name="mode">Player 2 plays only against player 1. Else the keyboard is for player 1.</param>
    public (TeamSelectionInput Player1, TeamSelectionInput Player2) Read(VsMode mode)
    {
        bool isForPlayer2 = mode.ControllerOf(BattleSide.Team2) == BattleController.Player2
            && _isGamePadConnected(PlayerIndex.One) && !_isGamePadConnected(PlayerIndex.Two);
        return (Read(PlayerIndex.One, !isForPlayer2), Read(PlayerIndex.Two, isForPlayer2));
    }

    internal static Func<PlayerIndex, string, InputMapping> Finder(PlayerInputMappings mappings)
        => (player, action) => mappings.TryGet(player, action, out InputMapping found)
            ? found
            : throw new InvalidOperationException($"The player input mapping has no action '{action}'.");

    private TeamSelectionInput Read(PlayerIndex player, bool hasKeyboard) => new()
    {
        Left = IsHeld(player, MenuActions.Left, MenuActions.KeyLeft, hasKeyboard),
        Right = IsHeld(player, MenuActions.Right, MenuActions.KeyRight, hasKeyboard),
        Up = IsHeld(player, MenuActions.Up, MenuActions.KeyUp, hasKeyboard),
        Down = IsHeld(player, MenuActions.Down, MenuActions.KeyDown, hasKeyboard),
        Confirm = IsJustPressed(player, MenuActions.Confirm, MenuActions.KeyConfirm, hasKeyboard),
        Cancel = IsJustPressed(player, MenuActions.Cancel, MenuActions.KeyCancel, hasKeyboard),
    };

    private bool IsHeld(PlayerIndex player, string button, string key, bool hasKeyboard)
        => _find(player, button).Pressed || (hasKeyboard && _find(player, key).Pressed);

    private bool IsJustPressed(PlayerIndex player, string button, string key, bool hasKeyboard)
        => IsJustPressed(_find(player, button)) || (hasKeyboard && IsJustPressed(_find(player, key)));

    private static bool IsJustPressed(InputMapping action) => action is { Pressed: true, PressedPreviousFrame: false };
}
