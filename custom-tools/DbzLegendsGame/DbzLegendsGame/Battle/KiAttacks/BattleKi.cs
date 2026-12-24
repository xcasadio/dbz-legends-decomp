using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The ki of a battle: the volleys of the fighters and their blasts, what surrounds each fighter, and the sparks of the blows.
/// The rules of the blows decide what a blast does to the fighter it touches.
/// </summary>
public sealed class BattleKi : IGameplayEventListener, IDisposable
{
    // The most blasts one fighter can have in flight.
    private const int BlastsPerFighter = 30;

    private readonly World _world;
    private readonly BattleFlow _flow;
    private readonly BattleFighters _fighters;
    private readonly GameplayEventBus _events;
    private readonly BattleKiDocuments _documents;
    private readonly Func<Vector3> _cameraRight;
    private readonly Random _random;
    private readonly KiBlastBodyContacts _contacts = new();
    private readonly KiBlastField _field;
    private readonly SortedList<int, Seat> _seats = [];
    private readonly List<Entity> _smooth = [];
    private Action<Entity>? _smoothed;

    /// <param name="cameraRight">The right of the screen in the world, a unit vector.</param>
    public BattleKi(World world, BattleFlow flow, BattleFighters fighters, GameplayEventBus events, BattleKiDocuments documents,
        Func<Vector3> cameraRight, Random random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(flow);
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(cameraRight);
        ArgumentNullException.ThrowIfNull(random);
        _world = world;
        _flow = flow;
        _fighters = fighters;
        _events = events;
        _documents = documents;
        _cameraRight = cameraRight;
        _random = random;
        Effects = new BattleEffects(world, documents.Assets.Effects, documents.Settings.Effects, random);
        // The events of the blows show the impacts: a guarded blast has other sparks.
        _field = new KiBlastField(world, documents.Assets.Blast, documents.Settings, _contacts, fighters.Hits, random,
            BlastsPerFighter * BattleSeats.Count, added: Smooth);
        events.Register(this);
        flow.SuperAttackStarted += Clear;
    }

    /// <summary>The short effects of the battle.</summary>
    public BattleEffects Effects { get; }

    /// <summary>The blasts in flight.</summary>
    public int BlastCount => _field.FlyingCount;

    /// <summary>Adds what a fighter needs for its ki. To call before the fighter joins the battle, with the volley it gets.</summary>
    /// <param name="body">What the blasts touch.</param>
    /// <param name="character">The number of the fighter in the tables of the game.</param>
    public IKiBlastVolley Add(int seat, IFighterBody body, AnimatedSpriteComponent sprite, int character)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(sprite);
        FighterKiAttackStats stats = _documents.Fighters.Of(character);
        var launcher = new FighterKiBlastLauncher(seat, _documents.Settings, stats, _fighters.StateOf, () => _fighters.Time, _field);
        var view = new FighterKiView(_world, sprite, _documents.Assets, _documents.Settings, stats, Effects, _random);
        _seats.Add(seat, new Seat(view, launcher));
        _contacts.Add(seat, body);
        foreach (Entity shown in view.SmoothEntities)
            Smooth(shown);
        return new KiBlastVolley(_documents.Settings, stats, () => _fighters.EnergyOf(seat), launcher, _random);
    }

    /// <summary>Has every entity that moves drawn between two steps, those to come too.</summary>
    public void SmoothWith(Action<Entity> smooth)
    {
        ArgumentNullException.ThrowIfNull(smooth);
        _smoothed = smooth;
        _smooth.ForEach(smooth);
        _smooth.Clear();
    }

    /// <summary>How high a fighter aims at its opponent now.</summary>
    public ShotHeight AimOf(int seat)
    {
        FighterSnapshot fighter = _fighters.StateOf(seat);
        return KiBlastAim.HeightOf(_documents.Settings, _fighters.StateOf(fighter.Target).Position - fighter.Position);
    }

    /// <summary>The start of an advanced attack.</summary>
    public void PulseAura(int seat) => _seats[seat].View.Pulse();

    /// <summary>A fighter starts or stops leaving images behind it.</summary>
    public void SetLeavesImages(int seat, bool leavesImages) => _seats[seat].LeavesImages = leavesImages;

    /// <summary>Moves the blasts. To call before the fighters act: a blast that leaves is moved already.</summary>
    public void UpdateBlasts(float seconds)
    {
        if (!_flow.AreFightersSuspended)
            _field.Update(seconds, _fighters.Time);
    }

    /// <summary>Follows what the fighters do. To call after they acted.</summary>
    public void UpdateViews(float seconds)
    {
        foreach ((int number, Seat seat) in _seats)
        {
            if (!_flow.Roster.IsStanding(number))
            {
                seat.View.Stop();
                continue;
            }

            if (_flow.AreFightersSuspended)
                continue;
            FighterSnapshot fighter = _fighters.StateOf(number);
            bool isAble = fighter.Status.Condition == FighterCondition.Able;
            var pose = new FighterKiPose(fighter.HasAura, _fighters.MotionOf(number).Direction,
                isAble && fighter.Status.Action == FighterAction.Charge,
                isAble && fighter.Status.Action == FighterAction.Shoot ? seat.Launcher.Hand : null, seat.LeavesImages);
            seat.View.Update(pose, fighter.Position, seconds);
        }
    }

    /// <summary>Places what surrounds the fighters, after they moved.</summary>
    public void Show()
    {
        foreach ((int number, Seat seat) in _seats)
            seat.View.Place(_fighters.StateOf(number).Position);
    }

    public void OnGameplayEvent(IGameplayEvent gameplayEvent)
    {
        switch (gameplayEvent)
        {
            case HitLanded { Attack: FighterAction.Strike } hit:
                Effects.LightHit(_fighters.StateOf(hit.Target).Position, isGuarded: false);
                break;
            case HitLanded { Attack: FighterAction.Shoot } hit:
                Effects.BlastImpact(hit.Position);
                break;
            case HitLanded { Attack: FighterAction.RushForward or FighterAction.RushClockwise or FighterAction.RushCounterclockwise } hit:
                Effects.ComboHit(hit.Position);
                break;
            case HitLanded hit:
                Effects.HeavyHit(hit.Position, _fighters.StateOf(hit.Attacker).Position, _cameraRight());
                break;
            case HitGuarded { Attack: FighterAction.Strike } hit:
                Effects.LightHit(_fighters.StateOf(hit.Target).Position, isGuarded: true);
                break;
            case HitGuarded hit:
                Effects.GuardedHit(hit.Position);
                break;
        }
    }

    public void Dispose()
    {
        _events.Unregister(this);
        _flow.SuperAttackStarted -= Clear;
        _field.Remove();
        foreach (Seat seat in _seats.Values)
            seat.View.Remove();
        Effects.Dispose();
    }

    /// <summary>A scene starts with nothing of the fight.</summary>
    private void Clear(SuperAttackRequested request)
    {
        _field.StopAll();
        Effects.StopAll();
        foreach (Seat seat in _seats.Values)
            seat.View.Stop();
    }

    private void Smooth(Entity entity)
    {
        if (_smoothed is null)
            _smooth.Add(entity);
        else
            _smoothed(entity);
    }

    private sealed class Seat(FighterKiView view, FighterKiBlastLauncher launcher)
    {
        public FighterKiView View { get; } = view;
        public FighterKiBlastLauncher Launcher { get; } = launcher;
        public bool LeavesImages { get; set; }
    }
}

/// <summary>What the ki of a battle reads from the project.</summary>
public sealed record BattleKiDocuments(KiAttackAssets Assets, KiAttackSettings Settings, FighterKiAttackTable Fighters)
{
    /// <exception cref="InvalidOperationException">The project does not have one of the documents.</exception>
    public static BattleKiDocuments Load(AssetContentManager assets) => new(
        BattleData.Load<KiAttackAssets>(assets, BattleData.KiAttackAssetsName),
        BattleData.Load<KiAttackSettings>(assets, BattleData.KiAttackSettingsName),
        BattleData.Load<FighterKiAttackTable>(assets, BattleData.FighterKiAttacksName));
}
