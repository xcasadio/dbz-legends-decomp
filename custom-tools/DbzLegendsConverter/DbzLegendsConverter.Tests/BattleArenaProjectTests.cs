using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Primitives.ThreeD;
using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Models;
using DbzLegendsConverter;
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
        ProjectWriter.Write(Output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath), Arenas, Constants);
        Files = Json("AssetInfos.json")["asset_infos"]!
            .ToDictionary(info => Guid.Parse((string)info["id"]!), info => (string)info["file_name"]!);
    }

    public string Output { get; } = Path.Combine(Path.GetTempPath(), $"dbz-arenas-{Guid.NewGuid():N}");
    public VsExeConstants Constants { get; }
    public IReadOnlyList<BattleArenaSource> Arenas { get; }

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
    public void The_ground_picture_only_misses_rows_and_columns_31_and_63(int number)
    {
        PsxImageDecoder.RgbaImage stored = Arena(number).Ground;
        ImageResult png = Png(BattleArenaWriter.GroundName(number));

        int[] kept = Enumerable.Range(0, 64).Where(i => i is not (31 or 63)).ToArray();
        Assert.Equal((62, 62), (png.Width, png.Height));
        for (int y = 0; y < 62; y++)
        {
            for (int x = 0; x < 62; x++)
                Assert.Equal(Pixel(stored.Rgba, 64, kept[x], kept[y]), Pixel(png.Data, 62, x, y));
        }
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_backdrop_picture_has_the_two_views_side_by_side(int number)
    {
        PsxImageDecoder.RgbaImage stored = Arena(number).Backdrop;
        ImageResult png = Png(BattleArenaWriter.BackdropName(number));

        Assert.Equal((254, 127), (png.Width, png.Height));
        for (int y = 0; y < 127; y++)
        {
            for (int x = 0; x < 127; x++)
            {
                Assert.Equal(Pixel(stored.Rgba, 128, x, y), Pixel(png.Data, 254, x, y));
                Assert.Equal(Pixel(stored.Rgba, 128, x, y + 128), Pixel(png.Data, 254, x + 127, y));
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
    public void The_ground_is_a_square_at_height_0_that_repeats_its_picture_every_512_units(int number)
    {
        StaticModelMesh mesh = Mesh(BattleArenaWriter.GroundName(number));

        Assert.Equal(new Vector3(-3072, 0, -3072), mesh.Min);
        Assert.Equal(new Vector3(3072, 0, 3072), mesh.Max);
        Assert.All(mesh.GetVertices(), vertex =>
        {
            Assert.Equal(Vector3.UnitY, vertex.Normal);
            // The game's z is -z here: u follows x and v follows the game's z, from the origin.
            Assert.Equal(new Vector2(vertex.Position.X, -vertex.Position.Z) / 512, vertex.TextureCoordinate);
        });
        Assert.All(Triangles(mesh), triangle => Assert.True(FacesItsNormal(triangle)));
        // 62 shown pixels over 512 units: 31 pixels over 256.
        Assert.Equal(62, Png(BattleArenaWriter.GroundName(number)).Width);
    }

    [Theory]
    [MemberData(nameof(ArenaNumbers))]
    public void The_backdrop_is_a_closed_cylinder_seen_from_the_inside(int number)
    {
        StaticModelMesh mesh = Mesh(BattleArenaWriter.BackdropName(number));
        IReadOnlyList<VertexPositionNormalTexture> vertices = mesh.GetVertices();

        Assert.Equal(-28, mesh.Min.Y);
        Assert.Equal(868, mesh.Max.Y);
        Assert.All(vertices, vertex =>
        {
            var flat = new Vector3(vertex.Position.X, 0, vertex.Position.Z);
            Assert.Equal(2281.7f, flat.Length(), 0.1f);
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

        Assert.Equal(new Vector2(0, -2281.7f), new Vector2(mesh.GetVertices()[0].Position.X, mesh.GetVertices()[0].Position.Z), new Near(0.1f));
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

    private sealed class Near(float tolerance) : IEqualityComparer<Vector2>
    {
        public bool Equals(Vector2 a, Vector2 b) => Vector2.Distance(a, b) <= tolerance;
        public int GetHashCode(Vector2 value) => 0;
    }
}
