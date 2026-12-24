using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The ki of the two fighters of the flight trial: their auras, their charge and their blasts. A blast that touches plays its
/// effects and nothing else: the rules of the blows belong to the fight.
/// </summary>
public sealed class FlightTrialKi : IDisposable
{
    private const int Blasts = 60;

    private readonly BattleEffects _effects;
    private readonly KiBlastPhysicsContacts _contacts;
    private readonly KiBlastField _field;
    private readonly Shooter[] _shooters;
    private float _time;

    /// <param name="numberOf">The number of a fighter in the tables of the game.</param>
    /// <param name="spriteOf">The sprite of a fighter.</param>
    /// <param name="smooth">Draws an entity between two steps.</param>
    public FlightTrialKi(World world, FlyingFighter player, FlyingFighter opponent, Func<FlyingFighter, int> numberOf,
        Func<FlyingFighter, AnimatedSpriteComponent> spriteOf, Action<Entity> smooth)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(opponent);
        ArgumentNullException.ThrowIfNull(numberOf);
        ArgumentNullException.ThrowIfNull(spriteOf);
        ArgumentNullException.ThrowIfNull(smooth);
        AssetContentManager content = world.Game.AssetContentManager;
        var assets = BattleData.Load<KiAttackAssets>(content, BattleData.KiAttackAssetsName);
        var settings = BattleData.Load<KiAttackSettings>(content, BattleData.KiAttackSettingsName);
        var table = BattleData.Load<FighterKiAttackTable>(content, BattleData.FighterKiAttacksName);
        var random = new Random();
        FlyingFighter[] fighters = [player, opponent];
        _effects = new BattleEffects(world, assets.Effects, settings.Effects, random);
        _contacts = new KiBlastPhysicsContacts(world.PhysicsWorld, settings.BlastRadius,
            entity => Array.Find(fighters, fighter => fighter.Body.Root.Owner == entity)?.Seat);
        _field = new KiBlastField(world, assets.Blast, settings, _contacts, new AlwaysHit(), random, Blasts, _effects.BlastImpact, smooth);
        _shooters = [Create(player, opponent), Create(opponent, player)];

        Shooter Create(FlyingFighter fighter, FlyingFighter target)
        {
            FighterKiAttackStats stats = table.Of(numberOf(fighter));
            var launcher = new FighterKiBlastLauncher(fighter.Seat, settings, stats,
                seat => seat == fighter.Seat ? fighter.Snapshot(target.Seat) : target.Snapshot(fighter.Seat), () => _time, _field, world.GameplayEvents);
            var view = new FighterKiView(world, spriteOf(fighter), assets, settings, stats, _effects, random);
            foreach (Entity entity in view.SmoothEntities)
                smooth(entity);
            return new Shooter(fighter, view, launcher, new KiBlastVolley(settings, stats, fighter.Flight.Energy, launcher, random));
        }
    }

    /// <summary>Adds the shots to the orders of a fighter, which stays while it shoots.</summary>
    public IFighterOrderSource WithShots(FlyingFighter fighter, IFighterOrderSource orders)
        => new ShootingOrders(orders, Array.Find(_shooters, shooter => shooter.Fighter == fighter)!.Volley);

    /// <summary>Moves the blasts. To call before the fighters get their orders.</summary>
    public void UpdateBlasts(float seconds)
    {
        _field.Update(seconds, _time);
        _time += seconds;
    }

    /// <summary>Follows what the fighters do. To call after they got their orders.</summary>
    public void UpdateViews(float seconds)
    {
        foreach ((FlyingFighter fighter, FighterKiView view, FighterKiBlastLauncher launcher, KiBlastVolley volley) in _shooters)
        {
            FighterFlight flight = fighter.Flight;
            var pose = new FighterKiPose(flight.Energy.HasAura, flight.Motion.Direction, flight.State == FlightState.Charge,
                volley.IsFinished ? null : launcher.Hand);
            view.Update(pose, fighter.Body.Position, seconds);
        }
    }

    /// <summary>Places what surrounds the fighters, after they moved.</summary>
    public void Show()
    {
        foreach (Shooter shooter in _shooters)
            shooter.View.Place(shooter.Fighter.Body.Position);
    }

    public void Dispose()
    {
        _field.Remove();
        foreach (Shooter shooter in _shooters)
            shooter.View.Remove();
        _effects.Dispose();
        _contacts.Dispose();
    }

    private sealed record Shooter(FlyingFighter Fighter, FighterKiView View, FighterKiBlastLauncher Launcher, KiBlastVolley Volley);

    private sealed class ShootingOrders(IFighterOrderSource orders, KiBlastVolley volley) : IFighterOrderSource
    {
        public FighterOrders Read(in FighterView view, float seconds)
        {
            FighterOrders read = orders.Read(view, seconds);
            if (volley.IsFinished && read.Shoot && view.Self.Status.Condition == FighterCondition.Able)
                volley.Start();
            if (volley.IsFinished)
                return read;

            volley.Update(read.Shoot, seconds);
            return read with { Flight = default };
        }
    }

    private sealed class AlwaysHit : IHitResolver
    {
        public KiBlastResponse RespondToKiBlast(int shooter, int target) => KiBlastResponse.Hit;

        public HitResult Resolve(in HitRequest hit) => new(HitOutcome.Landed);
    }
}
