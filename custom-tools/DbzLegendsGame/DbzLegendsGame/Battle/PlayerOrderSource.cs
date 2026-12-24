using CasaEngine.Framework.Input;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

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
    public const string AttackAction = "close-attack";
    public const string LeftAction = "left";
    public const string RightAction = "right";

    // The sequences of the same file: two quick presses of a direction.
    public const string DashUpSequence = "dash-up";
    public const string DashBackSequence = "dash-back";
    public const string DashLeftSequence = "dash-left";
    public const string DashRightSequence = "dash-right";

    // Directions, then the attack.
    public const string AttackUpSequence = "attack-up";
    public const string AttackDownSequence = "attack-down";
    public const string AttackLeftSequence = "attack-left";
    public const string AttackRightSequence = "attack-right";
    public const string AttackLeftRightSequence = "attack-left-right";
    public const string AttackRightLeftSequence = "attack-right-left";
    public const string AttackLeftLeftSequence = "attack-left-left";
    public const string AttackRightRightSequence = "attack-right-right";
    public const string AttackClockwiseSequence = "attack-clockwise";
    public const string AttackCounterclockwiseSequence = "attack-counterclockwise";
    public const string AttackThreeTimesSequence = "attack-three-times";

    // Two quick presses of a direction, then the button of the ki.
    public const string EscapeUpSequence = "escape-up";
    public const string EscapeDownSequence = "escape-down";
    public const string EscapeLeftSequence = "escape-left";
    public const string EscapeRightSequence = "escape-right";

    // A direction, then the guard.
    public const string CounterUpSequence = "counter-up";
    public const string CounterDownSequence = "counter-down";
    public const string CounterLeftSequence = "counter-left";
    public const string CounterRightSequence = "counter-right";

    /// <summary>The guard pressed many times.</summary>
    public const string CallAssistSequence = "call-assist";

    private static readonly string[] Presses =
    [
        ForwardAction, BackAction, PowerAction, ShootAction, AttackAction, LeftAction, RightAction,
        DashUpSequence, DashBackSequence, DashLeftSequence, DashRightSequence,
        AttackUpSequence, AttackDownSequence, AttackLeftSequence, AttackRightSequence, AttackLeftRightSequence, AttackRightLeftSequence,
        AttackLeftLeftSequence, AttackRightRightSequence, AttackClockwiseSequence, AttackCounterclockwiseSequence, AttackThreeTimesSequence,
        EscapeUpSequence, EscapeDownSequence, EscapeLeftSequence, EscapeRightSequence,
        CounterUpSequence, CounterDownSequence, CounterLeftSequence, CounterRightSequence, CallAssistSequence,
    ];

    private readonly Func<string, bool> _isPressed;
    private readonly Func<string, bool> _isJustPressed;
    private readonly Func<Vector3> _right;
    private readonly HashSet<string> _pressed = [];

    /// <param name="camera">What the player sees: "left" and "right" are those of the screen.</param>
    public PlayerOrderSource(PlayerInput input, CameraComponent camera)
        : this((input ?? throw new ArgumentNullException(nameof(input))).IsActionPressed, input.IsActionJustPressed, () => RightOf(camera))
    {
        ArgumentNullException.ThrowIfNull(camera);
    }

    /// <param name="isPressed">Whether an action is held in this frame.</param>
    /// <param name="isJustPressed">Whether its press started in this frame.</param>
    /// <param name="right">The right of the screen in the world.</param>
    public PlayerOrderSource(Func<string, bool> isPressed, Func<string, bool> isJustPressed, Func<Vector3> right)
    {
        ArgumentNullException.ThrowIfNull(isPressed);
        ArgumentNullException.ThrowIfNull(isJustPressed);
        ArgumentNullException.ThrowIfNull(right);
        _isPressed = isPressed;
        _isJustPressed = isJustPressed;
        _right = right;
    }

    /// <summary>Keeps the presses of this frame. To call once per frame, before the steps of the fight.</summary>
    public void Sample()
    {
        foreach (string name in Presses)
        {
            if (_isJustPressed(name))
                _pressed.Add(name);
        }
    }

    /// <summary>Forgets the presses nobody read, before a player gets the control of a fighter.</summary>
    public void Clear() => _pressed.Clear();

    public FighterOrders Read(in FighterView view, float seconds)
    {
        bool isOpponentOnRight = Vector3.Dot(view.Opponent.Position - view.Self.Position, _right()) >= 0;
        bool isHit = view.Self.Reaction != FighterReaction.None;
        DashSide? escape = isHit ? Escape() : null;
        var orders = new FighterOrders
        {
            Flight = new FlightOrders
            {
                // A press shorter than a step still counts for one.
                Forward = Has(ForwardAction) || _isPressed(ForwardAction),
                ForwardPressed = Has(ForwardAction),
                Back = Has(BackAction) || _isPressed(BackAction),
                BackPressed = Has(BackAction),
                Power = Has(PowerAction) || _isPressed(PowerAction),
                PowerPressed = Has(PowerAction),
                Dash = escape ?? Dash(),
            },
            Attack = isHit ? null : Attack(view.Self.Status, isOpponentOnRight),
            Guard = _isPressed(GuardAction),
            Shoot = Has(ShootAction) || _isPressed(ShootAction),
            Counter = Counter(isOpponentOnRight),
            Escape = escape is not null,
            CallAssist = isHit && Has(CallAssistSequence),
        };
        Clear();
        return orders;
    }

    private bool Has(string press) => _pressed.Contains(press);

    private DashSide? Dash() => Side(DashUpSequence, DashBackSequence, DashLeftSequence, DashRightSequence);

    private DashSide? Escape() => Side(EscapeUpSequence, EscapeDownSequence, EscapeLeftSequence, EscapeRightSequence);

    private DashSide? Side(string up, string down, string left, string right)
        => Has(up) ? DashSide.Up : Has(down) ? DashSide.Back : Has(left) ? DashSide.Left : Has(right) ? DashSide.Right : null;

    /// <summary>What the attack button means depends on what the fighter does. The first match wins, as in the game.</summary>
    private FighterAction? Attack(FighterStatus self, bool isOpponentOnRight)
    {
        bool isToward = Has(isOpponentOnRight ? AttackRightSequence : AttackLeftSequence);
        bool isChase = self.Action switch
        {
            FighterAction.LaunchUp => Has(ForwardAction),
            FighterAction.LaunchDown => Has(BackAction),
            FighterAction.LaunchForward => Has(isOpponentOnRight ? RightAction : LeftAction),
            _ => false,
        };
        if (isChase)
            return FighterAction.Chase;

        switch (self.Action)
        {
            case FighterAction.Strike:
                return Has(isOpponentOnRight ? AttackRightRightSequence : AttackLeftLeftSequence) ? FighterAction.RushForward : Turn();
            case FighterAction.Chase:
                return Turn() ?? (Has(AttackThreeTimesSequence) ? FighterAction.RushForward : Launch(isToward));
            case FighterAction.RushForward:
                return Launch(isToward);
            case FighterAction.RushClockwise or FighterAction.RushCounterclockwise:
                return Launch(Has(AttackLeftSequence) || Has(AttackRightSequence));
            default:
                // Away from the opponent, then toward it.
                return Has(isOpponentOnRight ? AttackLeftRightSequence : AttackRightLeftSequence) ? FighterAction.LaunchForward
                    : Launch(false) ?? (Has(AttackAction) ? FighterAction.Strike : null);
        }
    }

    private FighterAction? Turn() => Has(AttackClockwiseSequence) ? FighterAction.RushClockwise
        : Has(AttackCounterclockwiseSequence) ? FighterAction.RushCounterclockwise
        : null;

    private FighterAction? Launch(bool isForward) => Has(AttackUpSequence) ? FighterAction.LaunchUp
        : Has(AttackDownSequence) ? FighterAction.LaunchDown
        : isForward ? FighterAction.LaunchForward
        : null;

    /// <summary>A launch is countered with its own direction.</summary>
    private FighterAction? Counter(bool isOpponentOnRight) => Has(CounterUpSequence) ? FighterAction.LaunchUp
        : Has(CounterDownSequence) ? FighterAction.LaunchDown
        : Has(isOpponentOnRight ? CounterRightSequence : CounterLeftSequence) ? FighterAction.LaunchForward
        : null;

    internal static Vector3 RightOf(CameraComponent camera)
    {
        Matrix view = camera.ViewMatrix;
        return new Vector3(view.M11, view.M21, view.M31);
    }
}
