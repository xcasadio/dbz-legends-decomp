using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;

namespace DbzLegendsGame.Battle;

/// <summary>The way from the opening shot of an arena to the framing of the fight: one smooth movement of the camera.</summary>
public sealed class BattleEntrance
{
    private readonly World _world;
    private readonly CameraComponent _camera;
    private readonly TargetGroupCameraComponent _group;
    private readonly float _seconds;
    private float _secondsLeft;

    /// <param name="camera">The camera of the arena, which holds the framing of the fight.</param>
    public BattleEntrance(World world, Entity camera, float seconds)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        _world = world;
        _camera = camera.GetRequiredComponent<CameraComponent>();
        _group = camera.GetRequiredComponent<TargetGroupCameraComponent>();
        _seconds = seconds;
    }

    public bool HasStarted { get; private set; }

    /// <summary>The camera frames the fighters, who can act.</summary>
    public bool IsOver => HasStarted && _secondsLeft <= 0;

    /// <summary>Ends the opening shot. The fighters are in the group of the camera already.</summary>
    public void Start()
    {
        if (HasStarted)
            return;
        HasStarted = true;
        _secondsLeft = _seconds;
        _world.CutsceneDirector.Stop();
        _group.BlendFrom(_camera, _seconds);
    }

    public void Update(float seconds)
    {
        if (HasStarted)
            _secondsLeft -= seconds;
    }
}
