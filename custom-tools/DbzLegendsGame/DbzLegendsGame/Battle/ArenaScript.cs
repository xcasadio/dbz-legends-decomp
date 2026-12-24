using CasaEngine.Framework.Physics;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using CasaEngine.Framework.Scripting;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The script of an arena: it keeps the mountains far behind what the camera looks at, turned to the camera, and scrolls their
/// picture when the camera turns; it keeps the ground under the camera. The engine runs the script of a world after its cameras.
/// </summary>
public class ArenaScript : GameplayProxy
{
    // The names the converter gives the entities of an arena.
    public const string CameraName = "camera";
    public const string BackdropName = "backdrop";
    public const string GroundName = "ground";

    /// <summary>Starts the names of the clouds.</summary>
    public const string CloudPrefix = "cloud-";

    private PerspectiveCameraComponent? _camera;
    private StaticModelComponent? _backdrop, _ground;

    /// <summary>The values of the arenas. Read when the world starts.</summary>
    protected BattleStageSettings Settings { get; private set; } = null!;

    protected internal static Entity Find(World world, string name)
    {
        ArgumentNullException.ThrowIfNull(world);
        return world.Entities.FirstOrDefault(entity => entity.Name == name)
               ?? throw new InvalidOperationException($"The world '{world.Name}' has no entity '{name}'.");
    }

    public override void InitializeWithWorld(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        Settings = BattleData.Load<BattleStageSettings>(world.Game.AssetContentManager, BattleData.StageSettingsName);
        _camera = Find(world, CameraName).GetRequiredComponent<PerspectiveCameraComponent>();
        _backdrop = Find(world, BackdropName).GetRequiredComponent<StaticModelComponent>();
        _ground = Find(world, GroundName).GetRequiredComponent<StaticModelComponent>();
    }

    public override void Update(float elapsedTime)
    {
        if (_camera is not null && _backdrop is not null)
            PlaceBackdrop(_camera, _backdrop, Settings);
        if (_camera is not null && _ground is not null)
            _ground.LocalPosition = GroundPlace(_camera, Settings);
    }

    /// <summary>
    /// Where the ground goes for the present pose of the camera. It moves by whole pictures, so that nothing on it seems to move
    /// (DrawStageGroundGrid @ 0x80041724).
    /// </summary>
    public static Vector3 GroundPlace(PerspectiveCameraComponent camera, BattleStageSettings settings)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(settings);
        Vector3 target = camera.KeptTarget ?? camera.WorldMatrixNoScale.Translation;
        float size = settings.GroundPictureSize;
        return new Vector3(MathF.Round(target.X / size) * size, 0, MathF.Round(target.Z / size) * size);
    }

    /// <summary>Places the backdrop for the present pose of the camera.</summary>
    public static void PlaceBackdrop(PerspectiveCameraComponent camera, StaticModelComponent backdrop, BattleStageSettings settings)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(backdrop);
        ArgumentNullException.ThrowIfNull(settings);
        Matrix view = camera.WorldMatrixNoScale;
        var ahead = new Vector3(view.Forward.X, 0, view.Forward.Z);
        // Straight down there is no side to put it on: it stays where it is.
        if (ahead.LengthSquared() < 1e-6f)
            return;

        ahead.Normalize();
        Vector3 target = camera.KeptTarget ?? view.Translation;
        // The heading of the camera: 0 along -Z, then clockwise from above, as the picture goes from left to right.
        float heading = MathF.Atan2(ahead.X, -ahead.Z);
        backdrop.LocalPosition = new Vector3(target.X, 0, target.Z) + ahead * settings.BackdropDistance;
        backdrop.LocalOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -heading);
        backdrop.SetUvOffset(0, new Vector2(heading / MathHelper.TwoPi * settings.BackdropPairsPerTurn, 0));
    }

    public override void Draw()
    {
    }

    public override void OnHit(Collision collision)
    {
    }

    public override void OnHitEnded(Collision collision)
    {
    }

    public override void OnBeginPlay(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        // The engine draws the collision volumes unless the game says no.
        if (world.Game.PhysicsDebugViewRendererComponent is { } volumes)
            volumes.DisplayPhysics = false;
    }

    public override void OnEndPlay(World world)
    {
    }

    public override IGameplayProxy Clone() => (IGameplayProxy)Activator.CreateInstance(GetType())!;
}
