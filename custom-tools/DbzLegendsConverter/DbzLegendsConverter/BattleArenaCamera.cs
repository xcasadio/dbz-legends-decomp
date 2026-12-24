using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.Cameras;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>A camera that looks down at a point above or below the middle of the arena, in CasaEngine units.</summary>
/// <param name="Pitch">Downward tilt, in radians.</param>
/// <param name="StartDegrees">Side of the eye when the shot starts: 0 is +Z, positive to +X.</param>
public sealed record BattleArenaShot(float FocusHeight, float Distance, double Pitch, float StartDegrees = 0)
{
    /// <summary>Horizontal distance from the focus to the eye.</summary>
    public float Radius => (float)(Distance * Math.Cos(Pitch));

    public float HeightAboveFocus => (float)(Distance * Math.Sin(Pitch));

    public float EyeHeight => FocusHeight + HeightAboveFocus;
}

/// <summary>The cameras of the arenas, which turn around the middle; the opening shot of a battle is the first one.</summary>
public static class BattleArenaCamera
{
    public const string EntityName = "camera";

    // Whole turns, so that each repetition starts at the angle where the previous one ends.
    private const int TurnsPerRepetition = 100;

    // The whole arena, and the ground behind the backdrop, from the farthest point of the orbit.
    private const float NearPlane = 16;
    private const float FarPlane = 8192;

    // The framing of the fight (add-battle-flight, design, decision 6): values adjusted to come near the distances of the game
    // for the whole arena, not values of the game.
    private const float CombatRadius = 79;
    private const float CombatNearest = 728;

    // The game stops at 3840, but from a target that it lowers under the fighters. Farther than this, the camera goes behind
    // the clouds of a row 3400 from the middle, and one of them whitens the picture when a blow sends a fighter up.
    private const float CombatFarthest = 2850;
    private const float CombatTargetHeight = 93.4f;
    private const float CombatHalfLifeSeconds = 0.05f;
    private static readonly Vector2 CombatFramingSize = new(0.791f, 0.471f);
    private static readonly Vector2 CombatScreenPosition = new(0, 0.012f);

    /// <summary>The opening shot of a battle.</summary>
    public static BattleArenaShot Opening(VsExeConstants constants)
        => new(constants.CameraTargetHeight, constants.CameraDistance, Radians(constants.CameraPitch));

    /// <summary>An angle of the game, in radians.</summary>
    public static double Radians(int angleUnits) => angleUnits * Math.Tau / VsExeConstants.AngleUnitsPerTurn;

    /// <summary>Counted in time: the game's step per frame times the target rate of its battle loop.</summary>
    public static double DegreesPerSecond(VsExeConstants constants)
        => constants.CameraYawStep * 360.0 / VsExeConstants.AngleUnitsPerTurn * constants.FramesPerSecond;

    /// <summary>The camera, placed where the shot starts.</summary>
    public static Entity BuildEntity(string worldName, VsExeConstants constants, BattleArenaShot shot)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathHelper.ToRadians(shot.StartDegrees));
        float halfHeight = constants.DisplayHeight / 2f;
        var camera = new PerspectiveCameraComponent
        {
            Name = EntityName,
            FieldOfView = 2 * MathF.Atan(halfHeight / constants.ProjectionDistance),
            // The game projects the centre of the view near the bottom of the screen.
            PictureOffset = new Vector2(
                (constants.ProjectionCenterX - constants.DisplayWidth / 2f) / constants.DisplayWidth,
                (constants.ProjectionCenterY - halfHeight) / constants.DisplayHeight),
            FarPlane = FarPlane,
            NearPlane = NearPlane,
            LocalPosition = Vector3.Transform(new Vector3(0, shot.EyeHeight, shot.Radius), turn),
            LocalOrientation = turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -(float)shot.Pitch),
        };
        var entity = new Entity(Ids.For($"entity:{worldName}:{EntityName}")) { Name = EntityName, RootComponent = camera };
        // Without a track of its own: the scenes of the super attacks give theirs.
        entity.AddComponent(new CameraTrackComponent());
        return entity;
    }

    /// <summary>The framing of the fight, for the camera of an arena: it keeps the fighters in the picture.</summary>
    /// <param name="targets">The names of the fighters, when the world has them.</param>
    public static void AddCombatFraming(Entity camera, BattleFlightConstants flight, params string[] targets)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(flight);
        // The yaw is the side of the eye: 0 is +Z. A negative pitch looks down.
        camera.AddComponent(new OrbitCameraComponent { Yaw = (float)Radians(flight.CombatYaw), Pitch = -(float)Radians(flight.CombatPitch) });
        var group = new TargetGroupCameraComponent
        {
            FramingSize = CombatFramingSize,
            ScreenPosition = CombatScreenPosition,
            TargetOffset = new Vector3(0, CombatTargetHeight, 0),
            TargetHalfLifeSeconds = CombatHalfLifeSeconds,
            DistanceHalfLifeSeconds = CombatHalfLifeSeconds,
        };
        group.SetDistanceRange(CombatNearest, CombatFarthest);
        group.SetNamedTargets(targets.Select(name => new CameraGroupTargetData(name, CombatRadius)).ToArray());
        camera.AddComponent(group);
    }

    /// <summary>The camera turns around the focus without end.</summary>
    /// <exception cref="InvalidOperationException">The engine refuses the cutscene; the message lists why.</exception>
    public static CutsceneAsset BuildCutscene(string name, VsExeConstants constants, BattleArenaShot shot)
    {
        var eye = new CameraShotPointData { RelativeTo = CameraShotRelativePoint.Focus };
        eye.Orbit.Degrees = shot.StartDegrees;
        eye.Orbit.Radius = shot.Radius;
        eye.Orbit.Height = shot.HeightAboveFocus;
        // Same sign as the game: at the angle a, the eye is at (sin a, cos a) in (x, z) (design, decision 6).
        eye.Orbit.DegreesPerSecond = (float)DegreesPerSecond(constants);
        eye.Orbit.Seconds = (float)(TurnsPerRepetition * 360 / DegreesPerSecond(constants));

        var repeat = new RepeatCutsceneActionData { Count = 0 };
        repeat.Actions.Add(new CameraShotCutsceneActionData
        {
            EntityName = EntityName,
            Focus = new CameraShotPointData { Position = new Vector3(0, shot.FocusHeight, 0) },
            Eye = eye,
            Wait = true,
        });

        var cutscene = new CutsceneAsset { Name = name, RootAction = repeat };
        CutsceneValidationResult validation = cutscene.Validate();
        if (!validation.IsValid)
            throw new InvalidOperationException($"Cutscene '{name}': {string.Join(" ", validation.Messages.Select(message => $"{message.Path}: {message.Message}"))}");
        return cutscene;
    }
}
