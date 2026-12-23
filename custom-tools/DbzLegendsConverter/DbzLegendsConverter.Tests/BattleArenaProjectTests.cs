using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Primitives.ThreeD;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Environment;
using CasaEngine.Framework.Rendering.Models;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using PsxTools;
using StbImageSharp;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>One conversion of the disc, whose files the tests then read back.</summary>
public sealed class ConvertedProject : IDisposable
{
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public ConvertedProject()
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);
        Constants = VsExeConstants.Read(inputs.VsExePath);
        Arenas = BattleArenaSource.ReadAll(inputs);
        Fighters = FighterSource.ReadAll(inputs, Constants);
        Flight = BattleFlightSource.Read(inputs);
        Hud = BattleHudSource.Read(inputs);
        KiAttacks = KiAttackSource.Read(inputs, Constants);
        ModeSelectSource modeSelect = ModeSelectSourceTests.Read();
        ProjectWriter.Write(Output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            modeSelect.Options, BootExeConstants.Read(inputs.BootExePath),
            MenuMusicSource.Read(inputs.MenuMusicPath), modeSelect, Arenas, Fighters, FighterSource.ReadShadow(inputs, Constants), Constants, Flight, KiAttacks,
            FighterAiConstants.Read(inputs.VsExePath), hud: Hud);
        Files = Json("AssetInfos.json")["asset_infos"]!
            .ToDictionary(info => Guid.Parse((string)info["id"]!), info => (string)info["file_name"]!);
    }

    public string Output { get; } = Path.Combine(Path.GetTempPath(), $"dbz-arenas-{Guid.NewGuid():N}");
    public VsExeConstants Constants { get; }
    public IReadOnlyList<BattleArenaSource> Arenas { get; }
    public IReadOnlyList<FighterSource> Fighters { get; }
    public BattleFlightSource Flight { get; }
    public BattleHudSource Hud { get; }
    public KiAttackSource KiAttacks { get; }

    /// <summary>The catalog: file by asset id.</summary>
    public IReadOnlyDictionary<Guid, string> Files { get; }

    public JObject Json(string relativePath) => JObject.Parse(File.ReadAllText(Path.Combine(Output, relativePath)));

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(Output))
            Directory.Delete(Output, recursive: true);
    }
}

public sealed class BattleArenaProjectTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    public static TheoryData<int> ArenaNumbers => new(Enumerable.Range(1, VsExeConstants.ArenaCount));

    private BattleArenaSource Arena(int number) => project.Arenas.Single(arena => arena.Number == number);

    private ImageResult Png(string name)
    {
        using FileStream stream = File.OpenRead(Path.Combine(project.Output, TitleScreenAssetWriter.ImagesDirectory, name + ".png"));
        return ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
    }

    private static byte[] Pixel(byte[] rgba, int width, int x, int y) => rgba.AsSpan((y * width + x) * 4, 4).ToArray();

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_ground_picture_is_the_whole_stored_picture(int number)
    {
        ImageResult png = Png(BattleArenaWriter.GroundName(number));

        Assert.Equal((64, 64), (png.Width, png.Height));
        Assert.Equal(Arena(number).Ground.Rgba, png.Data);
    }

    // Why the last row and column are kept: they continue the drawing. Joining two neighbours of a removed line leaves a
    // bigger step, over the 8 arenas, than the steps on both sides of the kept line.
    [Fact]
    public void Removing_the_last_row_or_column_breaks_the_drawing()
    {
        double kept = 0, removed = 0;
        foreach (BattleArenaSource arena in project.Arenas)
        {
            byte[] ground = arena.Ground.Rgba, backdrop = arena.Backdrop.Rgba;
            for (int i = 0; i < 64; i++)
            {
                foreach (int last in new[] { 31, 63 })
                {
                    Add(ground, 64, (last - 1, i), (last, i), ((last + 1) % 64, i));
                    Add(ground, 64, (i, last - 1), (i, last), (i, (last + 1) % 64));
                }
            }

            for (int y = 0; y < 128; y++)
            {
                Add(backdrop, 128, (126, y), (127, y), (0, y + 128));
                Add(backdrop, 128, (126, y + 128), (127, y + 128), (0, y));
            }
        }

        Assert.InRange(kept / 2, 0, removed * 0.8);

        void Add(byte[] rgba, int width, (int X, int Y) before, (int X, int Y) last, (int X, int Y) next)
        {
            kept += Step(rgba, width, before, last) + Step(rgba, width, last, next);
            removed += Step(rgba, width, before, next);
        }
    }

    private static int Step(byte[] rgba, int width, (int X, int Y) a, (int X, int Y) b)
    {
        byte[] first = Pixel(rgba, width, a.X, a.Y), second = Pixel(rgba, width, b.X, b.Y);
        return Enumerable.Range(0, 3).Sum(i => Math.Abs(first[i] - second[i]));
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_backdrop_picture_has_the_two_views_side_by_side(int number)
    {
        PsxImageDecoder.RgbaImage stored = Arena(number).Backdrop;
        ImageResult png = Png(BattleArenaWriter.BackdropName(number));

        Assert.Equal((256, 128), (png.Width, png.Height));
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                Assert.Equal(Pixel(stored.Rgba, 128, x, y), Pixel(png.Data, 256, x, y));
                Assert.Equal(Pixel(stored.Rgba, 128, x, y + 128), Pixel(png.Data, 256, x + 128, y));
            }
        }
    }

    // The materials are opaque: a transparent texel would show its colour instead of what is behind.
    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_pictures_have_no_transparent_pixel(int number)
    {
        foreach (string name in new[] { BattleArenaWriter.GroundName(number), BattleArenaWriter.BackdropName(number) })
        {
            byte[] rgba = Png(name).Data;
            Assert.DoesNotContain(Enumerable.Range(0, rgba.Length / 4), i => rgba[i * 4 + 3] != 255);
        }
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void Each_material_reloads_as_unlit_and_repeats_its_own_picture_without_smoothing(int number)
    {
        foreach (string name in new[] { BattleArenaWriter.GroundName(number), BattleArenaWriter.BackdropName(number) })
        {
            var material = new MaterialAsset();
            material.Load(project.Json(BattleArenaWriter.MaterialPath(name)));

            Assert.Empty(material.Validate());
            Assert.Equal("unlit-texture", material.DefinitionId);
            Assert.Equal("PointWrap", material.SamplerStateName);
            Assert.True(material.GetPropertyValueOrDefault("base_color_texture").TryGetTextureId(out Guid textureId));
            Assert.Equal(Path.Combine(TitleScreenAssetWriter.ImagesDirectory, name + ".texture"), project.Files[textureId]);
        }
    }

    private StaticModelMesh Mesh(string name)
    {
        var model = new StaticModel();
        model.Load(project.Json(BattleArenaWriter.ModelPath(name)));
        Assert.Equal(0, model.RootNode.MeshIndex);
        StaticModelMesh mesh = Assert.Single(model.Meshes);
        Assert.Equal(BattleArenaWriter.MaterialPath(name), project.Files[mesh.MaterialAssetId]);
        return mesh;
    }

    private static IEnumerable<VertexPositionNormalTexture[]> Triangles(StaticModelMesh mesh)
        => mesh.GetIndices().Chunk(3).Select(triangle => triangle.Select(index => mesh.GetVertices()[(int)index]).ToArray());

    // The engine draws the triangles whose vertices are clockwise for the viewer: seen from the side of the normal, the
    // cross product points away. The engine's own plane, visible from above, is the reference.
    private static bool FacesItsNormal(VertexPositionNormalTexture[] triangle)
        => Vector3.Dot(Vector3.Cross(triangle[1].Position - triangle[0].Position, triangle[2].Position - triangle[0].Position), triangle[0].Normal) < 0;

    [Fact]
    public void The_engine_plane_confirms_the_face_rule_used_here()
    {
        StaticModelMesh plane = StaticModel.CreateFromPrimitive(new PlanePrimitive()).Meshes[0];
        Assert.All(plane.GetVertices(), vertex => Assert.Equal(Vector3.UnitY, vertex.Normal));
        Assert.All(Triangles(plane), triangle => Assert.True(FacesItsNormal(triangle)));
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_ground_is_a_square_at_height_0_that_repeats_its_picture_from_the_middle(int number)
    {
        StaticModelMesh mesh = Mesh(BattleArenaWriter.GroundName(number));

        Assert.Equal(new Vector3(-3072, 0, -3072), mesh.Min);
        Assert.Equal(new Vector3(3072, 0, 3072), mesh.Max);
        Assert.All(mesh.GetVertices(), vertex =>
        {
            Assert.Equal(Vector3.UnitY, vertex.Normal);
            // The game's z is -z here: u follows x and v follows the game's z, from the origin.
            // A pixel keeps its size in the game: 31 over a cell of 256 units.
            Vector2 pixels = vertex.TextureCoordinate * Png(BattleArenaWriter.GroundName(number)).Width;
            Assert.Equal(new Vector2(vertex.Position.X, -vertex.Position.Z) * 31 / 256, pixels, new Near(0.01f));
        });
        Assert.All(Triangles(mesh), triangle => Assert.True(FacesItsNormal(triangle)));
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_backdrop_is_a_closed_cylinder_seen_from_the_inside(int number)
    {
        StaticModelMesh mesh = Mesh(BattleArenaWriter.BackdropName(number));
        IReadOnlyList<VertexPositionNormalTexture> vertices = mesh.GetVertices();

        // The 127 rows that the game draws stand on the ground; the last one is under it.
        Assert.Equal(870.4f, mesh.Max.Y, 0.1f);
        Assert.Equal(-870.4f / 127, mesh.Min.Y, 0.01f);
        Assert.All(vertices, vertex =>
        {
            var flat = new Vector3(vertex.Position.X, 0, vertex.Position.Z);
            Assert.Equal(2275.7f, flat.Length(), 0.2f);
            Assert.Equal(-1, Vector3.Dot(vertex.Normal, Vector3.Normalize(flat)), 1e-4f);
            Assert.Equal(vertex.Position.Y > 0 ? 0 : 1, vertex.TextureCoordinate.Y);
        });
        Assert.All(Triangles(mesh), triangle => Assert.True(FacesItsNormal(triangle)));

        // Closed, with 8 whole pairs of views in a turn: the picture meets itself at the seam.
        Assert.Equal(vertices[0].Position, vertices[^2].Position);
        Assert.Equal(vertices[1].Position, vertices[^1].Position);
        Assert.Equal(0, vertices[0].TextureCoordinate.X);
        Assert.Equal(8, vertices[^1].TextureCoordinate.X);
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_backdrop_starts_straight_ahead_and_reads_from_left_to_right(int number)
    {
        StaticModelMesh mesh = Mesh(BattleArenaWriter.BackdropName(number));

        Assert.Equal(new Vector2(0, -2275.7f), new Vector2(mesh.GetVertices()[0].Position.X, mesh.GetVertices()[0].Position.Z), new Near(0.2f));
        foreach (VertexPositionNormalTexture[] triangle in Triangles(mesh))
        {
            // From the centre, looking outward, the viewer's right is forward x up.
            Vector3 right = Vector3.Cross(-triangle[0].Normal, Vector3.UnitY);
            foreach (VertexPositionNormalTexture other in triangle[1..])
            {
                float moved = Vector3.Dot(other.Position - triangle[0].Position, right);
                float u = other.TextureCoordinate.X - triangle[0].TextureCoordinate.X;
                Assert.True(u == 0 ? MathF.Abs(moved) < 0.01f : MathF.Sign(u) == MathF.Sign(moved));
            }
        }
    }

    private World LoadWorld(int number)
    {
        var world = new World();
        world.Load(project.Json(BattleArenas.WorldPath(number)));
        return world;
    }

    private Entity EntityOf(int number, string name)
    {
        JToken[] references = project.Json(BattleArenas.WorldPath(number))["entity_references"]!.ToArray();
        return references.Select(node =>
        {
            // Written inline, without an entity asset.
            Assert.Equal(Guid.Empty, Guid.Parse((string)node["asset_id"]!));
            var entity = new Entity();
            entity.Load((JObject)node["entity"]!);
            return entity;
        }).Single(entity => entity.Name == name);
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void Each_world_shows_its_own_models_which_the_catalog_resolves(int number)
    {
        World world = LoadWorld(number);
        Assert.Equal(BattleArenas.WorldPath(number), project.Files[world.Id]);

        foreach ((string entity, string model) in new[] { ("ground", BattleArenaWriter.GroundName(number)), ("backdrop", BattleArenaWriter.BackdropName(number)) })
        {
            var component = Assert.IsType<StaticModelComponent>(EntityOf(number, entity).RootComponent);
            Assert.Equal(BattleArenaWriter.ModelPath(model), project.Files[component.StaticModelAssetId]);
            Assert.Equal(Vector3.Zero, component.LocalPosition);
        }
    }

    // Some pixels of the top row are clouds in arenas 6 and 7, so the colour compared is the most common one.
    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_sky_has_the_colour_of_the_top_of_the_backdrop(int number)
    {
        ImageResult backdrop = Png(BattleArenaWriter.BackdropName(number));
        IGrouping<Color, int> top = Enumerable.Range(0, backdrop.Width)
            .GroupBy(x => new Color(backdrop.Data[x * 4], backdrop.Data[x * 4 + 1], backdrop.Data[x * 4 + 2]))
            .MaxBy(group => group.Count())!;

        Assert.True(top.Count() > backdrop.Width * 9 / 10);
        // The files of arena 8 themselves differ, by one step of the 5-bit blue: 31 in the picture, 30 in the colour table.
        Assert.Equal(EnvironmentBackgroundMode.SolidColor, LoadWorld(number).EnvironmentSettings.BackgroundMode);
        Color sky = LoadWorld(number).EnvironmentSettings.BackgroundColor;
        Assert.Equal(number == 8 ? new Color(sky.R, sky.G, (byte)255) : sky, top.Key);
    }

    [Fact]
    public void The_sky_of_arena_1_is_the_stored_colour_widened_from_5_bits()
    {
        Assert.Equal(new Color(164, 213, 255), LoadWorld(1).EnvironmentSettings.BackgroundColor);
    }

    // The fog of the engine (Fog.fxh, linear mode without height attenuation), written again here.
    private static float FogAmount(FogSettings fog, float distance)
        => Math.Clamp((distance - fog.Start) / (fog.End - fog.Start), 0, 1) * fog.MaxOpacity;

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_fog_brightens_the_ground_like_the_game_at_any_camera_height(int number)
    {
        FogSettings fog = LoadWorld(number).EnvironmentSettings.Fog;
        byte[] ground = Png(BattleArenaWriter.GroundName(number)).Data;
        Vector3 mean = new Vector3(
            (float)Enumerable.Range(0, 64 * 64).Average(i => ground[i * 4]),
            (float)Enumerable.Range(0, 64 * 64).Average(i => ground[i * 4 + 1]),
            (float)Enumerable.Range(0, 64 * 64).Average(i => ground[i * 4 + 2])) / 255;

        Assert.Equal(FogMode.Linear, fog.Mode);
        Assert.False(fog.HeightFalloffEnabled);
        // 8192 and beyond: the game stops at twice the colour.
        foreach (float distance in new[] { 0f, 1000f, 2000f, 3700f, 8192f, 20000f })
        {
            Vector3 shown = Vector3.Lerp(mean, fog.Color * fog.ColorIntensity, FogAmount(fog, distance));
            Vector3 game = mean * Math.Min(1 + distance / 8192, 2);
            Assert.Equal(game.X, shown.X, 0.001f);
            Assert.Equal(game.Y, shown.Y, 0.001f);
            Assert.Equal(game.Z, shown.Z, 0.001f);
        }

        // The fog hides a small part of the picture only, so the pattern of the ground stays visible far away.
        Assert.InRange(FogAmount(fog, 20000), 0, 0.15f);
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void Only_the_backdrop_ignores_the_fog(int number)
    {
        Assert.False(DisablesFog(BattleArenaWriter.GroundName(number)));
        Assert.True(DisablesFog(BattleArenaWriter.BackdropName(number)));

        bool DisablesFog(string name)
        {
            var material = new MaterialAsset();
            material.Load(project.Json(BattleArenaWriter.MaterialPath(name)));
            return material.TryGetPropertyValue("disable_fog", out MaterialValue value) && value.TryGetBoolean(out bool disabled) && disabled;
        }
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_camera_frames_the_arena_like_the_game(int number)
    {
        var camera = Assert.IsType<PerspectiveCameraComponent>(EntityOf(number, "camera").RootComponent);

        Assert.Equal(2 * Math.Atan(120.0 / 512), camera.FieldOfView, 1e-5);
        Assert.True(camera.FarPlane > 5000);

        // The game: x' = 160 + 512 x / z, y' = 239 + 512 y / z, with the eye 1568 behind the focus and 22.5 degrees down.
        Matrix view = Matrix.Invert(Matrix.CreateFromQuaternion(camera.LocalOrientation) * Matrix.CreateTranslation(camera.LocalPosition));
        double pitch = Math.PI / 8, scale = 120 / Math.Tan(camera.FieldOfView / 2);
        foreach (Vector3 point in new Vector3[] { new(0, 352, 0), new(0, 0, 0), new(300, 0, 400), new(-500, 200, -900), new(0, 868, -2520) })
        {
            Vector3 seen = Vector3.Transform(point, view);
            double x = 160 + camera.PictureOffset.X * 320 + scale * seen.X / -seen.Z;
            double y = 120 + camera.PictureOffset.Y * 240 - scale * seen.Y / -seen.Z;

            double gameY = -(point.Y - 352), gameZ = -point.Z;
            double depth = 1568 + gameZ * Math.Cos(pitch) + gameY * Math.Sin(pitch);
            double down = gameY * Math.Cos(pitch) - gameZ * Math.Sin(pitch);
            Assert.Equal(160 + 512 * point.X / depth, x, 0.01);
            Assert.Equal(239 + 512 * down / depth, y, 0.01);
        }
    }

    [Fact]
    public void The_camera_makes_one_turn_in_34_2_seconds_without_end()
    {
        var cutscene = new CutsceneAsset();
        cutscene.Load(project.Json(BattleArenaWriter.OpeningPath));
        Assert.True(cutscene.Validate().IsValid);

        var repeat = Assert.IsType<RepeatCutsceneActionData>(cutscene.RootAction);
        Assert.Equal(0, repeat.Count);
        var shot = Assert.IsType<CameraShotCutsceneActionData>(Assert.Single(repeat.Actions));
        Assert.Equal(new Vector3(0, 352, 0), shot.Focus.Position);
        Assert.Equal(CameraShotRelativePoint.Focus, shot.Eye.RelativeTo);

        CameraShotOrbitData orbit = shot.Eye.Orbit;
        Assert.Equal(1568, Math.Sqrt(orbit.Radius * orbit.Radius + orbit.Height * orbit.Height), 0.01);
        Assert.Equal(22.5, Math.Atan2(orbit.Height, orbit.Radius) * 180 / Math.PI, 0.001);
        Assert.Equal(34.2, 360 / orbit.DegreesPerSecond, 0.1);
        // Whole turns: the repetition does not jump.
        double turns = (double)orbit.DegreesPerSecond * orbit.Seconds / 360;
        Assert.Equal(Math.Round(turns), turns, 1e-4);
        Assert.DoesNotContain("frames", project.Json(BattleArenaWriter.OpeningPath).ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void Each_world_starts_with_the_camera_cutscene_from_its_first_position(int number)
    {
        Assert.Equal(BattleArenaWriter.OpeningPath, project.Files[LoadWorld(number).StartupCutsceneAssetId]);
        SceneComponent camera = EntityOf(number, "camera").RootComponent;
        Assert.Equal(0, Vector3.Distance(new Vector3(0, 952.05f, 1448.64f), camera.LocalPosition), 0.01f);
    }

    [Fact]
    public void The_project_still_starts_on_the_title_screen()
    {
        JObject settings = project.Json(ProjectWriter.ProjectFileName);
        Assert.Contains($"\"{ProjectWriter.WorldRelativePath}\"", settings.ToString());
        Assert.DoesNotContain("arena", settings.ToString());
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void Each_arena_uses_the_whole_window_and_the_menus_keep_the_project_display(int number)
    {
        JToken declared = project.Json(BattleArenas.WorldPath(number))["virtual_resolution"]!;
        Assert.Equal("""{"mode":"Window"}""", declared.ToString(Newtonsoft.Json.Formatting.None));
        Assert.True(LoadWorld(number).UsesWindowResolution);

        Assert.Null(project.Json(ProjectWriter.WorldRelativePath)["virtual_resolution"]);
        JToken display = project.Json(ProjectWriter.ProjectFileName)["VirtualResolution"]!;
        Assert.Equal((320, 240, "IntegerFit"), ((int)display["Width"]!, (int)display["Height"]!, (string)display["Mode"]!));
    }

    // The camera has a vertical field of view: the height of the picture never changes, a wider window adds the sides.
    [Theory]
    [InlineData(960, 720)]
    [InlineData(1280, 720)]
    [InlineData(2560, 1080)]
    public void The_backdrop_and_the_ground_cover_the_width_of_the_window(int width, int height)
    {
        var camera = (PerspectiveCameraComponent)EntityOf(1, "camera").RootComponent;
        double tangent = Math.Tan(camera.FieldOfView / 2), aspect = (double)width / height;
        Matrix pose = Matrix.CreateFromQuaternion(camera.LocalOrientation) * Matrix.CreateTranslation(camera.LocalPosition);
        float radius = Mesh(BattleArenaWriter.BackdropName(1)).GetVertices()[0].Position.Length();
        float top = Mesh(BattleArenaWriter.BackdropName(1)).Max.Y, edge = Mesh(BattleArenaWriter.GroundName(1)).Max.X;
        radius = MathF.Sqrt(radius * radius - top * top);

        foreach (double x in new[] { -1.0, -0.5, 0, 0.5, 1 })
        {
            // From the bottom of the window to its top, the ray meets the ground, then the backdrop, then the sky above it.
            var seen = Enumerable.Range(0, 101).Select(i =>
            {
                double y = -1 + i / 50.0 + 2 * camera.PictureOffset.Y;
                Vector3 ray = Vector3.TransformNormal(new Vector3((float)(x * tangent * aspect), (float)(y * tangent), -1), pose);
                Vector3 eye = camera.LocalPosition;
                float a = ray.X * ray.X + ray.Z * ray.Z, b = eye.X * ray.X + eye.Z * ray.Z, c = eye.X * eye.X + eye.Z * eye.Z - radius * radius;
                float wall = (-b + MathF.Sqrt(b * b - a * c)) / a;
                float altitude = eye.Y + ray.Y * wall;
                if (altitude > top)
                    return 2;
                if (altitude >= 0)
                    return 1;
                Vector3 ground = eye + ray * (-eye.Y / ray.Y);
                Assert.InRange(MathF.Max(MathF.Abs(ground.X), MathF.Abs(ground.Z)), 0, edge);
                Assert.InRange(wall * ray.Length(), 0, camera.FarPlane);
                return 0;
            }).ToArray();
            Assert.Equal(seen.Order(), seen);
            Assert.Equal([0, 1, 2], seen.Distinct());
        }
    }

    // The game's own steps, in its axes (y down, z away), for the opening camera at yaw 0.
    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void Straight_ahead_the_backdrop_is_on_the_screen_lines_of_the_game_strip(int number)
    {
        double sin = Math.Sin(Math.PI / 8), cos = Math.Cos(Math.PI / 8);
        // The rotation of a camera that looks down: what is far goes up on the screen.
        (double Y, double Z) Rotate(double y, double z) => (y * cos - z * sin, y * sin + z * cos);

        // The view (0x800411B4): the focus is 352 up, so T = R x (0, 352, 0), pushed back by 1568.
        (double tY, double tZ) = Rotate(352, 0);
        tZ += 1568;
        // The strip (0x80041F08..0x80041F78): its origin is R x (0, 0, 1568 - T.z) + T.
        (double oY, double oZ) = Rotate(0, 1568 - tZ);
        double StripLine(double y)
        {
            (double sY, double sZ) = Rotate(y * 7, 2520);
            return 239 + 512 * (sY + oY + tY) / (sZ + oZ + tZ);
        }

        StaticModelMesh mesh = Mesh(BattleArenaWriter.BackdropName(number));
        SceneComponent camera = EntityOf(number, "camera").RootComponent;
        Matrix view = Matrix.Invert(Matrix.CreateFromQuaternion(camera.LocalOrientation) * Matrix.CreateTranslation(camera.LocalPosition));
        double CasaLine(Vector3 position)
        {
            Vector3 seen = Vector3.Transform(position, view);
            return 239 - 512 * seen.Y / -seen.Z;
        }

        // The first two vertices are straight ahead. The captures of PCSX-Redux show the foot on line 164 or 165.
        Assert.Equal(165.6, StripLine(4), 0.1);
        Assert.Equal(StripLine(-124), CasaLine(mesh.GetVertices()[0].Position), 0.05);
        VertexPositionNormalTexture[] ahead = [mesh.GetVertices()[0], mesh.GetVertices()[1]];
        Vector3 foot = Vector3.Lerp(ahead[0].Position, ahead[1].Position, 127f / 128);
        Assert.Equal(0, foot.Y, 0.01f);
        Assert.Equal(StripLine(4), CasaLine(foot), 0.05);
    }

    private sealed class Near(float tolerance) : IEqualityComparer<Vector2>
    {
        public bool Equals(Vector2 a, Vector2 b) => Vector2.Distance(a, b) <= tolerance;
        public int GetHashCode(Vector2 value) => 0;
    }
}
