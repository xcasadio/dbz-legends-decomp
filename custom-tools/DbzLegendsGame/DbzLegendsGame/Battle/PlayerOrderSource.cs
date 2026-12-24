using CasaEngine.Framework.Input;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The orders of a player, from the actions of its gamepad. The game reads the gamepad once per frame and the fight goes on
/// by steps of its own: a press waits for the next step, and only one step gets it.
/// </summary>
public sealed class PlayerOrderSource : IFighterOrderSource
{
    // The names the converter gives the actions (game-input.buttonsMapping). A player can change their buttons.
    public const string ForwardAction = "chase";
    public const string BackAction = "distance";
    public const string PowerAction = "charge";
    public const string GuardAction = "guard";
    public const string ShootAction = "ranged-attack";

    // The sequences of the same file: two quick presses of a direction.
    public const string DashUpSequence = "dash-up";
    public const string DashBackSequence = "dash-back";
    public const string DashLeftSequence = "dash-left";
    public const string DashRightSequence = "dash-right";

    private readonly Func<string, bool> _isPressed;
    private readonly Func<string, bool> _isJustPressed;
    private bool _forwardPressed;
    private bool _backPressed;
    private bool _powerPressed;
    private bool _shootPressed;
    private DashSide? _dash;

    public PlayerOrderSource(PlayerInput input)
        : this((input ?? throw new ArgumentNullException(nameof(input))).IsActionPressed, input.IsActionJustPressed)
    {
    }

    /// <param name="isPressed">Whether an action is held in this frame.</param>
    /// <param name="isJustPressed">Whether its press started in this frame.</param>
    public PlayerOrderSource(Func<string, bool> isPressed, Func<string, bool> isJustPressed)
    {
        ArgumentNullException.ThrowIfNull(isPressed);
        ArgumentNullException.ThrowIfNull(isJustPressed);
        _isPressed = isPressed;
        _isJustPressed = isJustPressed;
    }

    /// <summary>Keeps the presses of this frame. To call once per frame, before the steps of the fight.</summary>
    public void Sample()
    {
        _forwardPressed |= _isJustPressed(ForwardAction);
        _backPressed |= _isJustPressed(BackAction);
        _powerPressed |= _isJustPressed(PowerAction);
        _shootPressed |= _isJustPressed(ShootAction);
        _dash = _isJustPressed(DashUpSequence) ? DashSide.Up
            : _isJustPressed(DashBackSequence) ? DashSide.Back
            : _isJustPressed(DashLeftSequence) ? DashSide.Left
            : _isJustPressed(DashRightSequence) ? DashSide.Right
            : _dash;
    }

    /// <summary>Forgets the presses nobody read, before a player gets the control of a fighter.</summary>
    public void Clear()
    {
        _forwardPressed = _backPressed = _powerPressed = _shootPressed = false;
        _dash = null;
    }

    public FighterOrders Read(in FighterView view, float seconds)
    {
        var orders = new FighterOrders
        {
            Flight = new FlightOrders
            {
                // A press shorter than a step still counts for one.
                Forward = _forwardPressed || _isPressed(ForwardAction),
                ForwardPressed = _forwardPressed,
                Back = _backPressed || _isPressed(BackAction),
                BackPressed = _backPressed,
                Power = _powerPressed || _isPressed(PowerAction),
                PowerPressed = _powerPressed,
                Dash = _dash,
            },
            Guard = _isPressed(GuardAction),
            Shoot = _shootPressed || _isPressed(ShootAction),
        };
        Clear();
        return orders;
    }
}
