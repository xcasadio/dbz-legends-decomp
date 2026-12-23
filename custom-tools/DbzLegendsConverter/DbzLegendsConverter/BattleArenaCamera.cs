using CasaEngine.Framework.Cutscenes;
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
        return new Entity(Ids.For($"entity:{worldName}:{EntityName}")) { Name = EntityName, RootComponent = camera };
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
