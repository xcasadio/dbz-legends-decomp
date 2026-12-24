using CasaEngine.Core.Logging;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Streaming;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Rendering.ScreenEffects;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.Transform;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>A fighter of a battle, with what shows it.</summary>
/// <param name="Character">The number of the character, 1 to 38.</param>
/// <param name="Body">Its entity, which has its animated sprite.</param>
/// <param name="Shadow">The entity of its shadow, on the ground.</param>
public sealed record SuperSceneFighter(int Seat, int Character, Entity Body, Entity Shadow);

/// <summary>
/// Plays the super attacks of a battle: the picture goes black, the scene is played in the arena by two doubles of the fighters
/// while the fighters themselves are hidden, then the picture goes black again and the fight comes back. A scene that is skipped,
/// or that the project does not have, ends the same way. The rules suspend the fighters meanwhile and apply the result.
/// </summary>
public sealed class SuperScenePlayer : ISuperSceneStage, IDisposable
{
    // The fades of the game: 8 steps, and 4 to come back to the fight (FUN_80042054 with 0x20 and 0x40).
    public const float FadeSeconds = 0.4f;
    public const float ReturnSeconds = 0.2f;

    /// <summary>Start does nothing before: the button of the last blow must not skip the scene.</summary>
    public const float SkipDelaySeconds = 0.5f;

    // In front of the shadow, which is one unit in front of the ground.
    private const float DoubleDepthOffset = 2;

    private readonly World _world;
    private readonly FighterMeleeTable? _voices;
    private readonly IReadOnlyList<SuperSceneFighter> _fighters;
    private readonly PerspectiveCameraComponent _camera;
    private readonly CutsceneDirector _director;
    private readonly ScreenEffectService? _screen;
    private readonly ScreenEffectLayer _screenLayer;
    private readonly Dictionary<int, Assets> _assets = [];
    private readonly Dictionary<string, AssetHandle<SoundAsset>> _sounds = [];
    private readonly List<Double> _doubles = [];
    private Entity? _stage;
    private Phase _phase;
    private float _elapsed, _shown;
    private SuperScene? _scene;
    private MusicTrackHandle? _music;
    private Vector2 _pictureOffset;
    private List<Entity> _hidden = [];
    private bool _isSceneOver;

    private enum Phase
    {
        Idle,
        ToBlack,
        Scene,
        SceneToBlack,
    }

    /// <summary>What a scene needs, loaded before the fight: a long track takes some time to read.</summary>
    private sealed record Assets(AssetHandle<CutsceneAsset> Cutscene, IReadOnlyList<AssetHandle<TransformTrackAsset>> Tracks);

    /// <summary>The one who plays a role in place of a fighter.</summary>
    private sealed record Double(string Role, Entity Body, AnimatedSpriteComponent Sprite, Entity Shadow, string Code, int Character)
    {
        public AudioVoiceHandle Shout { get; set; }
    }

    /// <param name="table">Who plays which scene.</param>
    /// <param name="voices">The banks of their shouts, or null for none.</param>
    /// <param name="fighters">Everyone in the battle.</param>
    /// <param name="camera">The camera of the arena, whose entity has a component for camera tracks.</param>
    public SuperScenePlayer(World world, SuperSceneTable table, FighterMeleeTable? voices, IReadOnlyList<SuperSceneFighter> fighters,
        PerspectiveCameraComponent camera)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(camera);
        _world = world;
        _voices = voices;
        _fighters = fighters;
        _camera = camera;
        // Over everything: under the screens, the engine covers the view of a 2D camera only.
        _screen = world.Game.ScreenEffectComponent?.Service;
        if (_screen is not null)
        {
            _screenLayer = _screen.Layer;
            _screen.Layer = ScreenEffectLayer.AboveUI;
        }

        _director = world.RuntimeSystems.CreateCutsceneDirector();
        _director.EventRaised += OnEvent;
        _director.Ended += OnEnded;
        foreach (int scene in ScenesOf(table, fighters.Select(fighter => fighter.Character)))
            Load(scene);
    }

    /// <inheritdoc/>
    public event Action? Finished;

    public bool IsPlaying => _phase != Phase.Idle;

    /// <summary>The scene being played, or null.</summary>
    public SuperScene? Scene => IsPlaying ? _scene : null;

    /// <summary>All the scenes some characters can play, alone or together.</summary>
    public static IEnumerable<int> ScenesOf(SuperSceneTable table, IEnumerable<int> characters)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(characters);
        return characters.Distinct().SelectMany(character => table.CharacterOf(character).Scenes
            .Concat(table.Groups.Where(group => group.Character == character).Select(group => group.Scene))).Distinct();
    }

    /// <summary>Starts to fade the fight out, then plays the scene.</summary>
    /// <exception cref="InvalidOperationException">A scene is already played.</exception>
    public void Start(SuperScene scene, int attacker, int target)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (IsPlaying)
            throw new InvalidOperationException("A super attack is already played.");

        _scene = scene;
        Load(scene.Number);
        if (_assets.ContainsKey(scene.Number))
        {
            // They enter the world hidden, so that they are ready when the scene starts.
            _stage = new Entity { Name = "super-scene-stage", RootComponent = new TransformComponent { Name = "super-scene-stage" } };
            _world.AddEntity(_stage);
            _doubles.Add(CreateDouble(SuperSceneRoles.Attacker, FighterOf(attacker)));
            _doubles.Add(CreateDouble(SuperSceneRoles.Target, FighterOf(target)));
        }

        Fade(toBlack: true, FadeSeconds);
        Enter(Phase.ToBlack);
    }

    /// <summary>Goes to the end of the scene, once it has been seen for a moment.</summary>
    /// <returns>Whether it does.</returns>
    public bool Skip()
    {
        if (_phase != Phase.Scene || _shown < SkipDelaySeconds)
            return false;
        FadeOut();
        return true;
    }

    /// <summary>To call at each update of the world, with its time.</summary>
    public void Update(float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (!IsPlaying)
            return;

        _elapsed += seconds;
        if (_phase == Phase.Scene)
            _shown += seconds;
        foreach (Double extra in _doubles)
        {
            Vector3 place = extra.Body.RootComponent.Position;
            extra.Shadow.RootComponent.LocalPosition = new Vector3(place.X, 0, place.Z);
        }

        switch (_phase)
        {
            case Phase.ToBlack when _elapsed >= FadeSeconds:
                ShowScene();
                break;
            case Phase.Scene when _isSceneOver:
                FadeOut();
                break;
            case Phase.SceneToBlack when _elapsed >= FadeSeconds:
                End();
                break;
        }
    }

    /// <summary>Stops at once, without the result: the battle is left.</summary>
    public void Dispose()
    {
        if (IsPlaying)
        {
            Restore();
            _screen?.Clear();
        }

        if (_screen is not null)
            _screen.Layer = _screenLayer;

        _director.EventRaised -= OnEvent;
        _director.Ended -= OnEnded;
        _world.RuntimeSystems.ReleaseCutsceneDirector(_director);
        foreach (Assets assets in _assets.Values)
        {
            assets.Cutscene.Dispose();
            foreach (AssetHandle<TransformTrackAsset> track in assets.Tracks)
                track.Dispose();
        }

        _assets.Clear();
        foreach (AssetHandle<SoundAsset> sound in _sounds.Values)
            sound.Dispose();
        _sounds.Clear();
    }

    private SuperSceneFighter FighterOf(int seat)
        => _fighters.FirstOrDefault(fighter => fighter.Seat == seat) ?? throw new ArgumentOutOfRangeException(nameof(seat), seat, "Nobody has this seat.");

    private void Load(int scene)
    {
        if (_assets.ContainsKey(scene) || AssetCatalog.Get(SuperSceneRoles.CutsceneName(scene)) is not { } cutscene)
            return;
        AssetContentManager content = _world.Game.AssetContentManager;
        _assets[scene] = new Assets(content.Acquire<CutsceneAsset>(cutscene.Id),
            new[] { SuperSceneRoles.Attacker, SuperSceneRoles.Target }.Select(role => AssetCatalog.Get(SuperSceneRoles.TrackName(scene, role)))
                .OfType<AssetInfo>().Select(track => content.Acquire<TransformTrackAsset>(track.Id)).ToArray());
    }

    private Double CreateDouble(string role, SuperSceneFighter fighter)
    {
        AnimatedSpriteComponent source = SpriteOf(fighter.Body);
        string code = FighterAnimator.CodeOf(source);
        var sprite = new AnimatedSpriteComponent
        {
            Name = "super-scene-" + role,
            OrientationMode = source.OrientationMode,
            LocalScale = source.LocalScale,
            DepthOffset = DoubleDepthOffset,
        };
        IEnumerable<Guid> own = AnimationsOf(_assets[_scene!.Number].Cutscene.Asset.RootAction, SuperSceneRoles.AnimationEvent(role))
            .Select(animation => AssetCatalog.Get($"{code}-{animation}")).OfType<AssetInfo>().Select(info => info.Id);
        sprite.DirectionalAnimationAssetIds.AddRange(source.DirectionalAnimationAssetIds.Union(own));

        var body = new Entity { Name = sprite.Name, RootComponent = sprite, IsVisible = false };
        Entity shadow = fighter.Shadow.Clone();
        shadow.Name = sprite.Name + "-shadow";
        shadow.IsVisible = false;
        // The engine takes an animated sprite for a still decoration, and would go on looking for it where it entered the world.
        body.ApplyExplicitPolicies(EntityPolicySet.DynamicDefault);
        shadow.ApplyExplicitPolicies(EntityPolicySet.DynamicDefault);
        _world.AddEntity(body);
        _world.AddEntity(shadow);
        return new Double(role, body, sprite, shadow, code, fighter.Character);
    }

    /// <summary>The animations that a cutscene asks for with an event.</summary>
    private static IEnumerable<string> AnimationsOf(CutsceneActionData action, string eventName) => action switch
    {
        ParallelCutsceneActionData parallel => parallel.Actions.SelectMany(child => AnimationsOf(child, eventName)),
        AtCutsceneActionData at => at.Actions.SelectMany(child => AnimationsOf(child, eventName)),
        EventCutsceneActionData { Payload: { } animation } shown when shown.Name == eventName => [animation],
        _ => [],
    };

    private static AnimatedSpriteComponent SpriteOf(Entity body)
        => body.RootComponent as AnimatedSpriteComponent ?? body.RootComponent.Children.OfType<AnimatedSpriteComponent>().First();

    /// <summary>The picture is black: the fighters leave their place to their doubles.</summary>
    private void ShowScene()
    {
        Enter(Phase.Scene);
        _shown = 0;
        _isSceneOver = false;
        if (!_assets.TryGetValue(_scene!.Number, out Assets? assets))
        {
            Logs.WriteWarning($"The project has no '{SuperSceneRoles.CutsceneName(_scene.Number)}': the super attack gives its result without a scene.");
            End();
            return;
        }

        // The clouds too: the game draws none while its camera looks at the ground or at someone near it (0x80041090), and the
        // camera of a scene goes through them.
        _hidden = [.. _fighters.SelectMany(static fighter => new[] { fighter.Body, fighter.Shadow })
            .Concat(_world.Entities.Where(static entity => entity.Name?.StartsWith(ArenaScript.CloudPrefix, StringComparison.Ordinal) == true))
            .Where(static entity => entity.IsVisible)];
        foreach (Entity entity in _hidden)
            entity.IsVisible = false;
        foreach (Double extra in _doubles)
            extra.Body.IsVisible = extra.Shadow.IsVisible = true;
        // The camera of a fight looks at the bottom of the screen; the tracks of the scenes are made for its middle.
        _pictureOffset = _camera.PictureOffset;
        _camera.PictureOffset = Vector2.Zero;
        PlayMusic();
        var roles = new Dictionary<string, Entity> { [SuperSceneRoles.Stage] = _stage! };
        foreach (Double extra in _doubles)
            roles[extra.Role] = extra.Body;
        _director.Play(assets.Cutscene.Asset, roles);
        Fade(toBlack: false, FadeSeconds);
    }

    private void FadeOut()
    {
        Fade(toBlack: true, FadeSeconds);
        if (_music is { } music)
            _world.Game.AudioSystemComponent?.Service?.Music.Stop(music, FadeSeconds);
        _music = null;
        Enter(Phase.SceneToBlack);
    }

    /// <summary>The picture is black again: back to the fight.</summary>
    private void End()
    {
        Restore();
        Fade(toBlack: false, ReturnSeconds);
        Finished?.Invoke();
    }

    private void Restore()
    {
        bool wasShown = _phase is Phase.Scene or Phase.SceneToBlack && _director.IsPlaying;
        _phase = Phase.Idle;
        _director.Stop();
        if (_hidden.Count > 0 || wasShown)
            _camera.PictureOffset = _pictureOffset;
        // One who fell meanwhile has left the battle.
        foreach (Entity entity in _hidden.Where(static entity => entity.IsEnabled))
            entity.IsVisible = true;
        _hidden = [];
        if (_music is { } music)
            _world.Game.AudioSystemComponent?.Service?.Music.Stop(music);
        _music = null;
        foreach (Double extra in _doubles)
        {
            _world.RemoveEntity(extra.Body);
            _world.RemoveEntity(extra.Shadow);
        }

        _doubles.Clear();
        if (_stage is not null)
            _world.RemoveEntity(_stage);
        _stage = null;
    }

    private void Enter(Phase phase)
    {
        _phase = phase;
        _elapsed = 0;
    }

    private void OnEvent(in CutsceneEventNotification notification)
    {
        if (notification.Name == SuperSceneRoles.EndEvent)
        {
            _isSceneOver = true;
            return;
        }

        if (SuperSceneRoles.ShouterOf(notification.Name) is { } shouter)
        {
            if (_doubles.FirstOrDefault(candidate => candidate.Role == shouter) is { } shouting && int.TryParse(notification.Payload, out int number))
                Shout(shouting, number);
            return;
        }

        string? role = SuperSceneRoles.RoleOf(notification.Name);
        if (_doubles.FirstOrDefault(candidate => candidate.Role == role) is not { } extra)
            return;
        string animation = $"{extra.Code}-{notification.Payload}";
        if (!extra.Sprite.SetCurrentAnimation(animation, forceReset: true))
            Logs.WriteWarning($"The super attack asks for the animation '{animation}', which '{extra.Body.Name}' does not have.");
    }

    // A scene that fails ends too: the fight must come back.
    private void OnEnded(object? sender, CutsceneEndedEventArgs e) => _isSceneOver = true;

    /// <summary>A fighter has one voice: a shout cuts the one before.</summary>
    private void Shout(Double extra, int number)
    {
        if (_world.Game.AudioSystemComponent?.Service is { } audio && _voices?.Of(extra.Character).VoiceSoundName(number) is { } name && FindSound(name) is { } sound)
        {
            audio.Stop(extra.Shout);
            extra.Shout = audio.PlaySound(sound, _world);
        }
    }

    private void PlayMusic()
    {
        if (_world.Game.AudioSystemComponent?.Service is { } audio && FindSound(_scene!.Music) is { } music)
            _music = audio.Music.Play(music, 0, _world);
    }

    private SoundAsset? FindSound(string name)
    {
        if (!_sounds.TryGetValue(name, out AssetHandle<SoundAsset>? sound))
        {
            if (AssetCatalog.Get(name) is not { } info)
                return null;
            _sounds[name] = sound = _world.Game.AssetContentManager.Acquire<SoundAsset>(info.Id);
        }

        return sound.Asset;
    }

    private void Fade(bool toBlack, float seconds)
    {
        byte from = toBlack ? (byte)0 : byte.MaxValue, to = toBlack ? byte.MaxValue : (byte)0;
        _screen?.StartFade(0, 0, 0, from, 0, 0, 0, to, seconds, SpriteBlendMode.AlphaBlend);
    }
}
