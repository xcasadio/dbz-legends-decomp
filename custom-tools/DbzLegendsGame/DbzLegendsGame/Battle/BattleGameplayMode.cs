using CasaEngine.Core.Time;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Cameras;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Battle.Hud;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// A battle in an arena: the two teams, their players and the AI, the camera, the music, the pause and the end. The rules run at
/// the fixed step of the characters; the rest follows once per frame.
/// </summary>
/// <param name="pads">What the two players press.</param>
/// <param name="random">Makes the choices of the battle.</param>
/// <param name="keyboard">Released at the end of the battle.</param>
/// <param name="bank">The sounds of the fighters, released at the end of the battle; null for a battle without them.</param>
public sealed class BattleGameplayMode(
    GameSession session, BattleDocuments documents, IReadOnlyList<BattlePad> pads, Random random, IDisposable? keyboard = null, BattleSoundBank? bank = null)
    : GameplayMode, IGameplayEventListener, IBattleHudSource
{
    public const string ShadowSuffix = "-shadow";

    // The entities the converter writes.
    public const string ShadowAsset = "battle-shadow";

    private readonly BattleSpace _space = new();
    private readonly List<Actor> _actors = [];
    private readonly List<string> _framed = [];
    private BattleFighters _fighters = null!;
    private BattleKi _ki = null!;
    private FighterEffects _effects = null!;
    private BattleDirector _director = null!;
    private BattleSteps _steps = null!;
    private BattleEntrance _entrance = null!;
    private BattleTrack _track = null!;
    private BattleSounds? _sounds;
    private SuperScenePlayer _scenes = null!;
    private TargetGroupCameraComponent _camera = null!;
    private float _framingRadius;
    private bool _isOver;
    private BattlePause _pause = null!;
    private KnockOutLook _knockOut = null!;

    /// <summary>The name of the fighter of a seat in the world.</summary>
    public static string FighterName(int seat) => $"fighter-{seat + 1}";

    /// <summary>The entity of a fighter in the project.</summary>
    /// <param name="code">The code of the fighter, which starts the names of its assets.</param>
    public static string FighterAsset(string code) => $"battle-{code}";

    /// <param name="place">The place in the team, from 0.</param>
    public static Vector3 StartPlace(BattleRules rules, BattleSide side, int place)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return (side == BattleSide.Team1 ? rules.Team1Places : rules.Team2Places)[place].ToVector3();
    }

    public BattleFlow Flow { get; private set; } = null!;

    public IBattleFighters Fighters => _fighters;

    /// <summary>What the screen of the battle shows. The cutscene that starts an arena opens it.</summary>
    public BattleHudViewModel Hud { get; private set; } = null!;

    public bool IsPaused => _pause.IsPaused;

    private CasaEngineGame Game => Context.World.Game;

    private AudioService? Audio => Game.AudioSystemComponent?.Service;

    /// <summary>A fighter with what shows it.</summary>
    private sealed record Actor(int Seat, Entity Entity, FighterBody Body, AnimatedSpriteComponent Sprite, FighterCombatAnimator Animator, Entity Shadow);

    public override void Start()
    {
        World world = Context.World;
        _pause = new BattlePause(world, pads);
        _knockOut = new KnockOutLook(documents.Rules, Game.ScreenEffectComponent?.Service);
        _knockOut.Open();
        BattleConfiguration configuration = session.Configuration;
        Flow = new BattleFlow(configuration, documents.Rules);
        _fighters = new BattleFighters(documents.Flight, documents.Melee, _space, Context.Events, new Random(random.Next()));
        if (bank is not null)
            _sounds = new BattleSounds(Context.Events, bank.Play, new Random(random.Next()));
        CameraComponent view = Find(ArenaScript.CameraName).GetRequiredComponent<CameraComponent>();
        Vector3 Right() => PlayerOrderSource.RightOf(view);
        _ki = new BattleKi(world, Flow, _fighters, Context.Events, documents.Ki, Right, new Random(random.Next()));
        _effects = new FighterEffects(_fighters, documents.Melee.Dust, Context.Events, effect => effect.PlayOn(_ki.Effects, _ki.PulseAura, Right()));
        for (int seat = 0; seat < BattleSeats.Count; seat++)
        {
            if (Flow.Roster.IsPresent(seat))
                Enter(seat);
        }

        Hud = new BattleHudViewModel(Flow, documents.Rules, documents.Hud, documents.Flight.MaximumKi);
        Context.Events.Register(this);
        Entity camera = Find(ArenaScript.CameraName);
        _camera = camera.GetRequiredComponent<TargetGroupCameraComponent>();
        _scenes = new SuperScenePlayer(world, documents.SuperScenes, documents.FighterMelees,
            [.. _actors.Select(actor => new SuperSceneFighter(actor.Seat, Flow.Roster.CharacterOf(actor.Seat), actor.Entity, actor.Shadow))],
            camera.GetRequiredComponent<PerspectiveCameraComponent>());
        _director = new BattleDirector(Flow, _fighters, Context.Events, [PadOf(BattleSide.Team1)?.Orders, PadOf(BattleSide.Team2)?.Orders],
            documents.Ai, documents.SuperScenes, random, _scenes);
        // After the rules put everyone at their place, while the picture is black.
        _scenes.Finished += _camera.SnapToTargets;
        _steps = new BattleSteps(world, seconds =>
        {
            _ki.UpdateBlasts(seconds);
            _director.Update(seconds);
            _effects.Update(seconds);
            foreach (Actor actor in _actors)
                _ki.SetLeavesImages(actor.Seat, _effects.LeavesImages(actor.Seat));
            _ki.UpdateViews(seconds);
        }, Show);
        _ki.SmoothWith(_steps.Smooth);
        foreach (Actor actor in _actors)
        {
            _steps.Smooth(actor.Entity);
            _steps.Smooth(actor.Shadow);
        }

        _framingRadius = _camera.GetNamedTargets().Select(target => (float?)target.Radius).FirstOrDefault()
                         ?? throw new InvalidOperationException($"The camera of the world '{world.Name}' frames nobody.");
        FrameFight();
        _entrance = new BattleEntrance(world, camera, documents.Rules.EnteringSeconds);
        _track = new BattleTrack(new BattleMusic(documents.Rules.Music, random), Audio, Game.AssetContentManager);
    }

    public override void Update(FrameTime frameTime)
    {
        if (IsPaused)
            return;
        ReadStart();
        if (IsPaused)
            return;

        _entrance.Update(frameTime.DeltaTime);
        ReadPads();
        FrameFight();
        _scenes.Update(frameTime.DeltaTime);
        _track.Follow(Flow.Phase);
        _knockOut.Update(Flow, frameTime.DeltaTime, SetVisible);
        Hud.Update(frameTime.DeltaTime, _fighters.StateOf);
        if (!_isOver && Flow.Result is { } result && Flow.PhaseSeconds >= documents.Rules.EndFadeSeconds)
        {
            _isOver = true;
            session.EndBattle(result);
        }
    }

    public override void Stop()
    {
        SetPaused(false);
        _steps.Dispose();
        _director.Dispose();
        _scenes.Dispose();
        _effects.Dispose();
        _ki.Dispose();
        _track.Dispose();
        _knockOut.Dispose();
        _sounds?.Dispose();
        bank?.Dispose();
        Context.Events.Unregister(this);
        keyboard?.Dispose();
    }

    public void OnGameplayEvent(IGameplayEvent gameplayEvent)
    {
        if (gameplayEvent is IBattleEvent battleEvent)
            Hud.Receive(battleEvent);
    }

    /// <summary>Stops the time of the game, its sounds and its music, or lets them go on.</summary>
    public void SetPaused(bool isPaused)
    {
        if (isPaused && Flow.CanPause)
            _pause.Begin();
        else if (!isPaused)
            _pause.End();
    }

    private Entity Find(string name) => ArenaScript.Find(Context.World, name);

    private BattlePad? PadOf(BattleSide side) => session.Configuration.TeamOf(side).Controller switch
    {
        BattleController.Player1 => pads[0],
        BattleController.Player2 => pads[1],
        _ => null,
    };

    /// <summary>The players that fight can start and pause, or the first one when the AI plays alone.</summary>
    private bool IsStartPressed() => StartPads().Any(pad => pad.IsStartPressed);

    private IEnumerable<BattlePad> StartPads()
    {
        BattlePad[] playing = [.. new[] { PadOf(BattleSide.Team1), PadOf(BattleSide.Team2) }.OfType<BattlePad>()];
        return playing.Length > 0 ? playing : [pads[0]];
    }

    private void ReadStart()
    {
        if (!IsStartPressed())
            return;
        if (Flow.Start())
            _entrance.Start();
        else if (_scenes.IsPlaying)
            _scenes.Skip();
        else
            SetPaused(true);
    }

    private void ReadPads()
    {
        foreach (BattleSide side in Enum.GetValues<BattleSide>())
        {
            if (PadOf(side) is not { } pad)
                continue;
            if (Flow.Phase == BattlePhase.Fighting)
                pad.Orders.Sample();
            else
                pad.Orders.Clear();

            if (pad.StepOf(side) is var step and not 0 && Flow.ChangeActive(side, step))
                pad.Orders.Clear();
            if (pad.StepOf(BattleRoster.Opposite(side)) is var next and not 0)
                Flow.ChangeTarget(side, next);
        }
    }

    /// <summary>The camera frames the two active fighters and their targets (0x80027670).</summary>
    private void FrameFight()
    {
        BattleRoster roster = Flow.Roster;
        int first = roster.ActiveOf(BattleSide.Team1), second = roster.ActiveOf(BattleSide.Team2);
        string[] names = [.. new[] { first, second, roster.TargetOf(first), roster.TargetOf(second) }.Distinct().Order().Select(FighterName)];
        if (names.SequenceEqual(_framed))
            return;
        _framed.Clear();
        _framed.AddRange(names);
        _camera.SetNamedTargets([.. names.Select(name => new CameraGroupTargetData(name, _framingRadius))]);
    }

    private void Enter(int seat)
    {
        BattleRoster roster = Flow.Roster;
        int character = roster.CharacterOf(seat);
        Entity entity = Find(FighterName(seat));
        AnimatedSpriteComponent sprite = entity.RootComponent.Children.OfType<AnimatedSpriteComponent>().Single();
        var body = new FighterBody(entity);
        Vector3 facing = Find(FighterName(roster.TargetOf(seat))).RootComponent.Position - body.Position;
        FighterMeleeStats melee = documents.FighterMelees.Of(character);
        _sounds?.Add(sprite, melee);
        _space.Add(seat, body);
        _fighters.Add(seat, new FighterSetup
        {
            Flight = documents.FighterFlights.Of(character),
            Melee = melee,
            Body = body,
            Orders = IdleOrderSource.Instance,
            Target = roster.TargetOf(seat),
            Health = documents.Rules.MaximumHealth,
            Facing = Vector3.Normalize(facing with { Y = 0 }),
            Volley = _ki.Add(seat, body, sprite, character),
        });
        _effects.Add(seat, sprite);
        _actors.Add(new Actor(seat, entity, body, sprite, new FighterCombatAnimator(sprite), Find(FighterName(seat) + ShadowSuffix)));
    }

    /// <summary>Places what follows the fighters, after a step.</summary>
    private void Show()
    {
        foreach (Actor actor in _actors)
        {
            if (!actor.Entity.IsEnabled)
                continue;
            if (!Flow.Roster.IsStanding(actor.Seat))
            {
                Leave(actor);
                continue;
            }

            // The one that falls goes on falling while the others wait.
            actor.Sprite.IsPlaybackPaused = Flow.AreFightersSuspended && !Flow.IsLeaving(actor.Seat);
            Vector3 place = actor.Body.Position;
            actor.Shadow.RootComponent.LocalPosition = place with { Y = 0 };
            // The engine chooses the drawn view from where the body looks.
            actor.Body.Face(_fighters.FacingOf(actor.Seat));
            actor.Animator.Show(_fighters, actor.Seat, _ki.AimOf(actor.Seat));
        }

        _ki.Show();
    }

    private void SetVisible(int seat, bool isVisible)
    {
        Actor actor = _actors.Single(actor => actor.Seat == seat);
        actor.Entity.IsVisible = isVisible;
        actor.Shadow.IsVisible = isVisible;
    }

    /// <summary>A defeated fighter is not in the way of the others any more.</summary>
    private void Leave(Actor actor)
    {
        _space.Remove(actor.Seat);
        foreach (Entity entity in new[] { actor.Entity, actor.Shadow })
        {
            entity.IsVisible = false;
            entity.IsEnabled = false;
        }
    }
}
