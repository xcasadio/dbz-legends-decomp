using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>What a scene places on the screen, and not in the world.</summary>
public sealed class SceneScreenTests
{
    private const uint Grey = 0x808080;

    private static readonly VsExeConstants Constants = VsExeConstants.Read(GameData.File(ConverterInputs.VsExe));
    private static readonly SceneCamera Camera = new(new ScenePoint(100, 3072, 0), new SceneVector(0, 0, 0), 1000);
    private static readonly SceneSpace Space = new(default);

    private static ScenePrimitive OnScreen(SceneCorners corners, uint color = Grey) => new(
        0, null, default, corners, color, color, color, color, 0, 0, 0, 0, 0, 1 << 7, true, false, 1, 0);

    private static SceneCorners Rectangle(int left, int top, int right, int bottom)
        => new(new ScenePoint(left, top, 0), new ScenePoint(right, top, 0), new ScenePoint(left, bottom, 0), new ScenePoint(right, bottom, 0));

    private static SceneShapes Build(params ScenePrimitive[] primitives)
    {
        var step = new SceneStep { Camera = Camera, Fighters = [] };
        step.Draws.Add(new SceneDraw(0, 0, 0, primitives));
        var memory = new SceneVideoMemory();
        // The colour 1 of the palette, for every pixel.
        memory.Copy(0, 0, 2, [0x0101, 0x7FFF]);
        return SceneLayers.Build(new SceneRecording("test", [step], []), memory, Space, Constants);
    }

    /// <summary>Where the camera of the game draws a corner of a layer, in pixels.</summary>
    private static (double X, double Y) Seen(SceneLayer layer, SceneCorner corner)
    {
        double[] place = layer.Position[0].Value, angles = layer.Angles[0].Value, scale = layer.Scale[0].Value;
        const double unit = Math.Tau / 4096;
        SceneTurn turn = SceneTurn.AboutY(angles[1] * unit).Then(SceneTurn.AboutX(angles[0] * unit)).Then(SceneTurn.AboutZ(angles[2] * unit));
        ScenePlace inWorld = new ScenePlace(place[0], place[1], place[2])
            + turn.Turn(new ScenePlace(corner.Place.X * scale[0], corner.Place.Y * scale[1], corner.Place.Z * scale[2]));
        ScenePlace seen = SceneSpace.CenteredOrientation(Camera, Constants).Inverse().Turn(inWorld - Space.Eye(Camera));
        return (160 + seen.X / -seen.Z * Constants.ProjectionDistance, 120 - seen.Y / -seen.Z * Constants.ProjectionDistance);
    }

    [Fact]
    public void A_triangle_of_the_screen_is_seen_where_the_scene_writes_it()
    {
        var corners = new SceneCorners(new ScenePoint(280, 150, 0), new ScenePoint(280, 150, 0), new ScenePoint(0, 0, 0), new ScenePoint(28, 0, 0));

        SceneLayer layer = Assert.Single(Build(OnScreen(corners)).Layers);

        (double, double)[] expected = [(280, 150), (280, 150), (0, 0), (28, 0)];
        Assert.All(Assert.Single(layer.Faces).Corners.Zip(expected), pair =>
        {
            (double x, double y) = Seen(layer, pair.First);
            Assert.Equal(pair.Second.Item1, x, 0.5);
            Assert.Equal(pair.Second.Item2, y, 0.5);
        });
    }

    [Fact]
    public void Colours_over_the_screen_are_flashes_of_their_own()
    {
        SceneShapes shapes = Build(OnScreen(Rectangle(0, 0, 320, 240)), OnScreen(Rectangle(0, 0, 320, 240), 0x202020), OnScreen(Rectangle(10, 10, 60, 40)));

        Assert.Equal(2, shapes.Flashes.Count);
        Assert.Single(shapes.Layers);
    }
}
