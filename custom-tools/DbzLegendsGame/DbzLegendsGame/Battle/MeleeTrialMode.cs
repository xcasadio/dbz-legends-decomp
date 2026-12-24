using CasaEngine.Core.Time;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The melee on its own: the first player fights an opponent that does nothing. It starts like the flight trial, whose entities
/// it uses.
/// </summary>
/// <param name="stage">The values of the arenas.</param>
public sealed class MeleeTrialMode(BattleStageSettings stage) : GameplayMode
{
    private const string StartAction = "start";
    private const int PlayerSeat = 0, OpponentSeat = 3;

    private readonly BattleSpace _space = new();
    private readonly List<Actor> _actors = [];
    private BattleFighters _fighters = null!;
    private BattleSteps? _steps;
    private BattleSoundBank? _bank;
    private BattleSounds? _sounds;
    private BattleEntrance _entrance = null!;
    private PlayerInput _input = null!;
    private PlayerOrderSource _orders = null!;
    private bool _isPlaying;

    /// <summary>What shows a fighter.</summary>
    private sealed record Actor(int Seat, FighterBody Body, FighterCombatAnimator Animator, SceneComponent Shadow)
    {
        public void Show(BattleFighters fighters)
        {
            Shadow.LocalPosition = new Vector3(Body.Position.X, 0, Body.Position.Z);
            Body.Face(fighters.FacingOf(Seat));
            Animator.Show(fighters, Seat);
        }
    }

    public override void Start()
    {
        World world = Context.World;
        T Load<T>(string name) where T : class => BattleData.Load<T>(world.Game.AssetContentManager, name);
        var flights = Load<FighterFlightTable>(BattleData.FighterFlightName);
        var melees = Load<FighterMeleeTable>(BattleData.FighterMeleeName);
        _fighters = new BattleFighters(Load<BattleFlightSettings>(BattleData.FlightSettingsName),
            Load<BattleMeleeSettings>(BattleData.MeleeSettingsName), _space, Context.Events, new Random());
        _bank = new BattleSoundBank(world.Game, world, BattleSounds.NamesOf(melees.Fighters));
        _sounds = new BattleSounds(Context.Events, _bank.Play, new Random());
        Entity player = Find(FlightTrialMode.PlayerName), opponent = Find(FlightTrialMode.OpponentName);
        Add(PlayerSeat, player, OpponentSeat, opponent, flights, melees);
        Add(OpponentSeat, opponent, PlayerSeat, player, flights, melees);

        _steps = new BattleSteps(world, _fighters.Update, () => _actors.ForEach(actor => actor.Show(_fighters)));
        foreach (Entity entity in new[] { player, opponent, ShadowOf(player), ShadowOf(opponent) })
            _steps.Smooth(entity);

        Entity camera = Find(ArenaScript.CameraName);
        _entrance = new BattleEntrance(world, camera, stage.EntranceSeconds);
        _input = new PlayerInput(new PlayerController { Player = new LocalPlayer { ControllerId = PlayerIndex.One } }, world.Game.InputComponent);
        _orders = new PlayerOrderSource(_input, camera.GetRequiredComponent<CameraComponent>());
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
            _fighters.SetOrderSource(PlayerSeat, _orders);
        }

        if (_isPlaying)
            _orders.Sample();
    }

    public override void Stop()
    {
        _steps?.Dispose();
        _steps = null;
        _sounds?.Dispose();
        _sounds = null;
        _bank?.Dispose();
        _bank = null;
    }

    private Entity Find(string name)
        => Context.World.Entities.FirstOrDefault(entity => entity.Name == name)
           ?? throw new InvalidOperationException($"The world '{Context.World.Name}' has no entity '{name}'.");

    private Entity ShadowOf(Entity fighter) => Find(fighter.Name + FlightTrialMode.ShadowSuffix);

    private void Add(int seat, Entity entity, int target, Entity opponent, FighterFlightTable flights, FighterMeleeTable melees)
    {
        AnimatedSpriteComponent sprite = entity.RootComponent.Children.OfType<AnimatedSpriteComponent>().Single();
        FighterFlightStats flight = flights.Of(FighterAnimator.CodeOf(sprite));
        FighterMeleeStats melee = melees.Of(flight.Number);
        _sounds!.Add(sprite, melee);
        var body = new FighterBody(entity);
        _space.Add(seat, body);
        _fighters.Add(seat, new FighterSetup
        {
            Flight = flight,
            Melee = melee,
            Body = body,
            Orders = IdleOrderSource.Instance,
            Target = target,
            Health = stage.StartHealth,
            Facing = opponent.RootComponent.Position - entity.RootComponent.Position,
        });
        _actors.Add(new Actor(seat, body, new FighterCombatAnimator(sprite), ShadowOf(entity).RootComponent));
    }
}
