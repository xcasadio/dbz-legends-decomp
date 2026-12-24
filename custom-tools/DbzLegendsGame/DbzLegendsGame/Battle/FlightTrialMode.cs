using CasaEngine.Core.Time;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The flight on its own: the first player drives a fighter in front of an opponent that does nothing. The opening shot goes on
/// until Start, then the camera goes to the framing of the fight, and the fighter obeys.
/// </summary>
/// <param name="stage">The values of the arenas.</param>
public sealed class FlightTrialMode(BattleStageSettings stage) : GameplayMode
{
    // The names the converter gives the entities of the trial.
    public const string PlayerName = "player";
    public const string OpponentName = "opponent";
    public const string ShadowSuffix = "-shadow";

    private const string StartAction = "start";

    private Actor _player = null!;
    private Actor _opponent = null!;
    private BattleSteps? _steps;
    private FlightTrialKi? _ki;
    private BattleEntrance _entrance = null!;
    private PlayerInput _input = null!;
    private PlayerOrderSource _orders = null!;
    private bool _isPlaying;

    /// <summary>A fighter with what shows it.</summary>
    private sealed record Actor(FlyingFighter Fighter, FighterAnimator Animator, SceneComponent Shadow)
    {
        public void Show()
        {
            Vector3 place = Fighter.Body.Position;
            Shadow.LocalPosition = new Vector3(place.X, 0, place.Z);
            Animator.Show(Fighter.Flight, Fighter.Body.IsOnGround);
        }
    }

    public override void Start()
    {
        World world = Context.World;
        var settings = BattleData.Load<BattleFlightSettings>(world.Game.AssetContentManager, BattleData.FlightSettingsName);
        var table = BattleData.Load<FighterFlightTable>(world.Game.AssetContentManager, BattleData.FighterFlightName);
        Entity player = Find(PlayerName), opponent = Find(OpponentName);
        _player = Create(0, player, opponent, settings, table);
        _opponent = Create(3, opponent, player, settings, table);

        _steps = new BattleSteps(world, seconds =>
        {
            _ki?.UpdateBlasts(seconds);
            FlyingFighter.UpdateDuel(_player.Fighter, _opponent.Fighter, seconds);
            _ki?.UpdateViews(seconds);
        }, () =>
        {
            _player.Show();
            _opponent.Show();
            _ki?.Show();
        });
        _ki = new FlightTrialKi(world, _player.Fighter, _opponent.Fighter,
            fighter => table.Of(FighterAnimator.CodeOf(SpriteOf(fighter.Body.Root.Owner))).Number, fighter => SpriteOf(fighter.Body.Root.Owner), _steps.Smooth);
        foreach (Entity entity in new[] { player, opponent, Find(PlayerName + ShadowSuffix), Find(OpponentName + ShadowSuffix) })
            _steps.Smooth(entity);

        _entrance = new BattleEntrance(world, Find(ArenaScript.CameraName), stage.EntranceSeconds);
        _input = new PlayerInput(new PlayerController { Player = new LocalPlayer { ControllerId = PlayerIndex.One } }, world.Game.InputComponent);
        _orders = new PlayerOrderSource(_input, Find(ArenaScript.CameraName).GetRequiredComponent<CameraComponent>());
    }

    public override void Update(FrameTime frameTime)
    {
        if (!_entrance.HasStarted && _input.IsActionJustPressed(StartAction))
            _entrance.Start();
        else
            _entrance.Update(frameTime.DeltaTime);

        if (!_isPlaying && _entrance.IsOver)
        {
            _isPlaying = true;
            _player.Fighter.Orders = _ki!.WithShots(_player.Fighter, _orders);
        }

        if (_isPlaying)
            _orders.Sample();
    }

    public override void Stop()
    {
        _steps?.Dispose();
        _steps = null;
        _ki?.Dispose();
        _ki = null;
    }

    private Entity Find(string name)
        => Context.World.Entities.FirstOrDefault(entity => entity.Name == name)
           ?? throw new InvalidOperationException($"The world '{Context.World.Name}' has no entity '{name}'.");

    private static AnimatedSpriteComponent SpriteOf(Entity entity)
        => entity.RootComponent.Children.OfType<AnimatedSpriteComponent>().Single();

    private Actor Create(int seat, Entity entity, Entity opponent, BattleFlightSettings settings, FighterFlightTable table)
    {
        AnimatedSpriteComponent sprite = SpriteOf(entity);
        var flight = new FighterFlight(settings, table.Of(FighterAnimator.CodeOf(sprite)),
            opponent.RootComponent.Position - entity.RootComponent.Position);
        return new Actor(new FlyingFighter(seat, flight, new FighterBody(entity), stage.StartHealth),
            new FighterAnimator(sprite), Find(entity.Name + ShadowSuffix).RootComponent);
    }
}
