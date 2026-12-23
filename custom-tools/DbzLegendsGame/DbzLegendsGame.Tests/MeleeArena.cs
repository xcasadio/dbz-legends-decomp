using CasaEngine.Framework.Gameplay;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Tests;

/// <summary>A battle whose fighters do what a test says. The first fighter is at the origin and looks to +X.</summary>
internal sealed class MeleeArena : IBattleSpace, IGameplayEventListener
{
    public const int Player = 0, Rival = 3;

    // The body of a fighter is a box: docs/FIGHTER_MELEE_COMBAT.md.
    private const float BodyHalfWidth = 25, BodyHeight = 50;

    private readonly float _seconds;
    private readonly bool _hasLimits;
    private readonly Dictionary<int, ArenaBody> _bodies = [];
    private readonly Dictionary<int, Script> _scripts = [];

    public MeleeArena(int rate, float distance, float height = 0, float rivalHeight = 0, bool hasLimits = false, FakeVolley? volley = null)
    {
        _seconds = 1f / rate;
        _hasLimits = hasLimits;
        GameplayEventBus events = new();
        events.Register(this);
        Fighters = new BattleFighters(FlightValues.Settings, MeleeValues.Settings, this, events, new Random(1));
        Add(Player, new Vector3(0, height, 0), Rival, volley);
        Add(Rival, new Vector3(distance, rivalHeight, 0), Player);
    }

    public BattleFighters Fighters { get; }
    public List<IBattleEvent> Events { get; } = [];

    public void Add(int seat, Vector3 position, int target, IKiBlastVolley? volley = null)
    {
        ArenaBody body = _bodies[seat] = new ArenaBody(position, _hasLimits);
        Script script = _scripts[seat] = new Script();
        Fighters.Add(seat, new FighterSetup
        {
            Flight = FlightValues.First, Melee = MeleeValues.First, Body = body, Orders = script, Target = target, Health = 1600,
            Facing = seat == Player ? Vector3.UnitX : -Vector3.UnitX,
            Volley = volley,
        });
    }

    public FighterSnapshot this[int seat] => Fighters.StateOf(seat);

    public FighterView View(int seat) => _scripts[seat].View;

    /// <summary>The orders of a fighter for the next update.</summary>
    public void Give(int seat, FighterOrders orders) => _scripts[seat].Next = orders;

    /// <summary>The orders of a fighter for every update without other ones.</summary>
    public void Hold(int seat, FighterOrders orders) => _scripts[seat].Held = orders;

    public void Attack(int seat, FighterAction attack) => Give(seat, new FighterOrders { Attack = attack });

    public void Update() => Fighters.Update(_seconds);

    public void Run(double seconds)
    {
        int count = (int)Math.Round(seconds / _seconds);
        for (int i = 0; i < count; i++)
            Update();
    }

    /// <summary>Runs until something is true; returns the time it took.</summary>
    public float RunUntil(Func<bool> isDone, float limit = 10)
    {
        float start = Fighters.Time;
        while (!isDone())
        {
            if (Fighters.Time - start > limit)
                throw new InvalidOperationException("It did not happen. Events: " + string.Join(", ", Events));
            Update();
        }

        return Fighters.Time - start;
    }

    public float RunUntilFree(int seat) => RunUntil(() => this[seat].Status is { Action: FighterAction.Stay, Condition: FighterCondition.Able });

    public IEnumerable<T> Of<T>() where T : IBattleEvent => Events.OfType<T>();

    void IGameplayEventListener.OnGameplayEvent(IGameplayEvent gameplayEvent) => Events.Add((IBattleEvent)gameplayEvent);

    bool IBattleSpace.Touches(int target, Vector3 from, Vector3 to)
    {
        Vector3 body = _bodies[target].Position;
        // With the rounding of the places.
        const float width = BodyHalfWidth + 0.01f;
        return Overlaps(body, from, to, Math.Max(width, 0), 0.01f);
    }

    int? IBattleSpace.FighterInWay(int mover, int ignored, Vector3 movement)
    {
        Vector3 from = _bodies[mover].Position, to = from + movement;
        foreach ((int seat, ArenaBody body) in _bodies)
        {
            if (seat != mover && seat != ignored && Overlaps(body.Position - Vector3.Up * BodyHeight / 2, from, to, 2 * BodyHalfWidth, BodyHeight / 2))
                return seat;
        }

        return null;
    }

    /// <summary>Whether a segment meets the box over a place, made larger.</summary>
    private static bool Overlaps(Vector3 feet, Vector3 from, Vector3 to, float halfWidth, float margin)
    {
        Vector3 minimum = new(feet.X - halfWidth, feet.Y - margin, feet.Z - halfWidth), maximum = new(feet.X + halfWidth, feet.Y + BodyHeight + margin, feet.Z + halfWidth);
        BoundingBox box = new(minimum, maximum);
        Vector3 way = to - from;
        if (box.Contains(from) != ContainmentType.Disjoint)
            return true;
        return way.Length() > 0 && new Ray(from, Vector3.Normalize(way)).Intersects(box) is { } distance && distance <= way.Length();
    }

    private sealed class Script : IFighterOrderSource
    {
        public FighterOrders? Next { get; set; }
        public FighterOrders Held { get; set; }
        public FighterView View { get; private set; }

        public FighterOrders Read(in FighterView view, float seconds)
        {
            View = view;
            FighterOrders orders = Next ?? Held;
            Next = null;
            return orders;
        }
    }
}

/// <summary>A volley that loads in one second and leaves in half a second.</summary>
internal sealed class FakeVolley : IKiBlastVolley
{
    private float _left = 0.5f;

    public float Charge { get; private set; }
    public int Shots { get; private set; }
    public bool IsFinished => Shots > 0 && _left <= 0.0001f;
    public bool IsCancelled { get; private set; }

    public void Start() => (Charge, Shots, _left, IsCancelled) = (0, 0, 0.5f, false);

    public void Update(bool isHeld, float seconds)
    {
        if (isHeld)
        {
            Charge = Math.Min(Charge + seconds, 1);
            return;
        }

        Shots = 5;
        _left -= seconds;
    }

    public void Cancel() => IsCancelled = true;
}
