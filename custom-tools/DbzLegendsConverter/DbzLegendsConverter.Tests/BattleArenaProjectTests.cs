using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Materials.Runtime;
using DbzLegendsConverter;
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
}
