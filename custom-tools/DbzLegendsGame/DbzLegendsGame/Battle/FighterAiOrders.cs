using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>Drives a fighter with a <see cref="FighterAi"/>. The only place that turns what the game wants into orders.</summary>
public sealed class FighterAiOrders(FighterAi ai) : IFighterOrderSource
{
    // What was already asked for once, told by the changes of the fighter that acts.
    private int? _counterAsked, _chaseAsked;
    private FighterAction? _lastLaunch;

    /// <summary>The fighter is the active one of its team. The teams keep it up to date.</summary>
    public bool IsActive { get; set; }

    /// <summary>A player drives the opponent. The teams keep it up to date.</summary>
    public bool IsOpponentPlayer { get; set; }

    public FighterOrders Read(in FighterView view, float seconds)
    {
        FighterSnapshot self = view.Self, opponent = view.Opponent;
        if (self.Status.IsLaunching)
            _lastLaunch = self.Status.Action;

        var situation = new FighterAiSituation
        {
            Self = self.Status,
            Target = opponent.Status,
            TargetId = opponent.Seat,
            IsTargetPlayer = IsOpponentPlayer,
            IsActive = IsActive,
            Distance = (opponent.Position - self.Position).Length(),
            HeightGap = Math.Abs(opponent.Position.Y - self.Position.Y),
            Ki = self.Ki,
            HasAura = self.HasAura,
            CanGoForward = view.Allowed.Contains(FighterAction.Forward),
            CanFollowUp = self.Status.IsLaunching ? view.Allowed.Contains(FighterAction.Chase) : AllowsLaunch(view.Allowed),
            ComboLength = self.Combo,
        };
        FighterOrders orders = Convert(ai.Update(situation, seconds), self.Status);

        // A launch is only countered by the fighter its attacker faces, and which faces it.
        if (view.Incoming is { CanCounter: true } incoming && incoming.Attacker == opponent.Seat && _counterAsked != opponent.Status.Changes)
        {
            _counterAsked = opponent.Status.Changes;
            if (ai.WantsToCounter(situation, opponent.Ki))
                orders = orders with { Counter = incoming.Attack };
        }

        bool isChasing = self.Status is { Condition: FighterCondition.Able, Action: FighterAction.Chase };
        if (isChasing && _lastLaunch is { } launch && _chaseAsked != self.Status.Changes && AllowsLaunch(view.Allowed))
        {
            _chaseAsked = self.Status.Changes;
            orders = orders with { Attack = ai.AttackAfterChase(situation, launch) };
        }

        return orders;
    }

    /// <summary>A launch can follow a rush and a chase.</summary>
    private static bool AllowsLaunch(FighterActionSet allowed) =>
        allowed.Contains(FighterAction.LaunchUp) || allowed.Contains(FighterAction.LaunchDown) || allowed.Contains(FighterAction.LaunchForward);

    private static FighterOrders Convert(in FighterIntent intent, in FighterStatus self)
    {
        var orders = new FighterOrders { Aura = intent.Aura };
        switch (intent.Action)
        {
            case FighterAction.Stay:
                return orders;
            case FighterAction.Forward:
                return orders with { Flight = new FlightOrders { Forward = true, ForwardPressed = intent.IsNew } };
            case FighterAction.Back:
                return orders with { Flight = new FlightOrders { Back = true, BackPressed = intent.IsNew } };
            case FighterAction.Guard:
                return orders with { Guard = true };
            case FighterAction.Charge:
                // The aura prevents the charge.
                return orders with { Aura = false, Flight = new FlightOrders { Power = true } };
            case FighterAction.Shoot:
                return orders with { Shoot = true };
            case FighterAction.Dash:
                // The game only dashes to leave what it suffers.
                return orders with
                {
                    Escape = intent.IsNew && self.Condition != FighterCondition.Able,
                    Flight = new FlightOrders { Power = true, Dash = intent.Dash },
                };
            case FighterAction.Strike:
            case FighterAction.LaunchUp:
            case FighterAction.LaunchDown:
            case FighterAction.LaunchForward:
            case FighterAction.RushForward:
            case FighterAction.RushClockwise:
            case FighterAction.RushCounterclockwise:
            case FighterAction.Chase:
                return orders with { Attack = intent.IsNew ? intent.Action : null };
            // Under way, there is nothing more to ask. In VS.EXE too, only a pad calls a teammate (0x8004C3E0).
            case FighterAction.Escape:
            case FighterAction.CallAssist:
                return orders;
            default:
                throw new ArgumentOutOfRangeException(nameof(intent), intent.Action, null);
        }
    }
}
