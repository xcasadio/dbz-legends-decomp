namespace DbzLegendsConverter;

/// <summary>A place or a direction, in the axes of the engine: y up, z towards the viewer.</summary>
public readonly record struct ScenePlace(double X, double Y, double Z)
{
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);

    public double[] ToArray() => [X, Y, Z];

    public static ScenePlace operator +(ScenePlace a, ScenePlace b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static ScenePlace operator -(ScenePlace a, ScenePlace b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static ScenePlace operator *(ScenePlace a, double scale) => new(a.X * scale, a.Y * scale, a.Z * scale);
}

/// <summary>A rotation in the axes of the engine, by rows.</summary>
public readonly record struct SceneTurn(ScenePlace Right, ScenePlace Up, ScenePlace Back)
{
    private const double Unit = Math.Tau / SceneMath.Turn;

    /// <summary>The rotation the game makes of three angles (RotMatrix): around z first, then y, then x.</summary>
    public static SceneTurn FromGame(ScenePoint angles)
        => AboutX(angles.X * Unit).Then(AboutY(-angles.Y * Unit)).Then(AboutZ(-angles.Z * Unit));

    /// <summary>The angles, in 4096ths of a turn, of the same rotation around z first, then x, then y: those of the effects.</summary>
    public double[] ToAngles()
    {
        double x = Math.Asin(Math.Clamp(-Up.Z, -1, 1));
        return [x / Unit, Math.Atan2(Right.Z, Back.Z) / Unit, Math.Atan2(Up.X, Up.Y) / Unit];
    }

    /// <summary>The rotations around x, y and z in the sense of the engine, in radians.</summary>
    public static SceneTurn AboutX(double angle) => new(new(1, 0, 0), new(0, Math.Cos(angle), -Math.Sin(angle)), new(0, Math.Sin(angle), Math.Cos(angle)));
    public static SceneTurn AboutY(double angle) => new(new(Math.Cos(angle), 0, Math.Sin(angle)), new(0, 1, 0), new(-Math.Sin(angle), 0, Math.Cos(angle)));
    public static SceneTurn AboutZ(double angle) => new(new(Math.Cos(angle), -Math.Sin(angle), 0), new(Math.Sin(angle), Math.Cos(angle), 0), new(0, 0, 1));

    public SceneTurn Inverse() => new(new(Right.X, Up.X, Back.X), new(Right.Y, Up.Y, Back.Y), new(Right.Z, Up.Z, Back.Z));

    /// <summary>The product: <paramref name="first"/> turns a point before this rotation does.</summary>
    public SceneTurn Then(SceneTurn first)
    {
        SceneTurn columns = first.Inverse();
        return new SceneTurn(Row(Right), Row(Up), Row(Back));

        ScenePlace Row(ScenePlace row) => new(Dot(row, columns.Right), Dot(row, columns.Up), Dot(row, columns.Back));
    }

    public ScenePlace Turn(ScenePlace point) => new(Dot(Right, point), Dot(Up, point), Dot(Back, point));

    private static double Dot(ScenePlace a, ScenePlace b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
}

/// <summary>Where a scene is played: its places are far from the middle of the world in the game, and around it here.</summary>
public sealed class SceneSpace(ScenePoint origin)
{
    // The places of the depth table are 4 units apart (DrawSpriteGroup @ 0x80052DB4).
    private const double DepthPlace = 4;

    // Far enough for the tolerance of the tracks to be less than a pixel, and nearer than the fighters.
    private const double ScreenDistance = 256;

    // The fade at the start of a scene: what comes before its end is hardly seen.
    public const int FadeSteps = 8;

    public ScenePoint Origin => origin;

    /// <summary>The middle of what the camera looks at once the scene is seen, so that the arena is around it.</summary>
    public static SceneSpace Of(SceneRecording recording)
    {
        ArgumentNullException.ThrowIfNull(recording);
        SceneVector[] targets = recording.Steps.Skip(FadeSteps).Select(static step => step.Camera.Target).ToArray();
        return new SceneSpace(new ScenePoint(
            (targets.Min(static target => target.X) + targets.Max(static target => target.X)) / 2, 0,
            (targets.Min(static target => target.Z) + targets.Max(static target => target.Z)) / 2));
    }

    public ScenePlace Place(ScenePoint point) => new(point.X - origin.X, -point.Y, origin.Z - point.Z);

    /// <summary>The height of the target already goes up.</summary>
    public ScenePlace Focus(SceneCamera camera) => new(camera.Target.X - origin.X, camera.Target.Y, origin.Z - camera.Target.Z);

    /// <summary>The orientation the game gives the camera.</summary>
    public static SceneTurn Orientation(SceneCamera camera) => SceneTurn.FromGame(camera.Angles).Inverse();

    public ScenePlace Eye(SceneCamera camera) => Focus(camera) + Orientation(camera).Turn(new ScenePlace(0, 0, camera.Distance));

    /// <summary>
    /// How far the game draws the middle of the view under the middle of the screen, in pixels (UpdateBattleScene @ 0x80034EAC):
    /// it depends on the pitch and on the distance.
    /// </summary>
    public static double PictureDrop(SceneCamera camera, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);
        double center = constants.DisplayHeight - Math.Sin(camera.Angles.X * Math.Tau / SceneMath.Turn) * camera.Distance;
        return Math.Clamp(center, 0, constants.DisplayHeight) - constants.DisplayHeight / 2.0;
    }

    /// <summary>
    /// The same view for a camera that draws its axis in the middle of the screen: it looks up by the angle of that drop. For a
    /// drop of 32 lines, nothing moves by more than 2 lines of the 240 of the screen.
    /// </summary>
    public static SceneTurn CenteredOrientation(SceneCamera camera, VsExeConstants constants)
        => Orientation(camera).Then(SceneTurn.AboutX(Math.Atan(PictureDrop(camera, constants) / constants.ProjectionDistance)));

    /// <summary>
    /// Where the middle of the screen is, before everything a scene shows, and how large a pixel is there: what is placed there
    /// and turned as the camera stays on the screen.
    /// </summary>
    public (ScenePlace Place, double Scale) Screen(SceneCamera camera, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);
        return (Eye(camera) - CenteredOrientation(camera, constants).Turn(new ScenePlace(0, 0, ScreenDistance)), ScreenDistance / constants.ProjectionDistance);
    }

    /// <summary>A place moved in the depth table: nearer to the camera, and smaller by as much so that it looks the same.</summary>
    /// <param name="depthOffset">The places of the table, less than 0 for nearer.</param>
    public (ScenePlace Place, double Scale) MoveInDepth(ScenePlace place, SceneCamera camera, int depthOffset)
    {
        ScenePlace way = Eye(camera) - place;
        double length = way.Length, nearer = -depthOffset * DepthPlace;
        return depthOffset == 0 || length <= nearer ? (place, 1) : (place + way * (nearer / length), (length - nearer) / length);
    }
}
