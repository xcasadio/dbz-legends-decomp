using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;
using DbzLegendsConverter;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using PsxTools;
using StbImageSharp;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class TitleScreenAssetWriterTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-title-assets-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    private (TitleScreenSource Source, TitleScreenAssets Assets) WriteInto(string directory)
    {
        Directory.CreateDirectory(directory);
        EngineEnvironment.ProjectPath = directory;
        EditorAssetCatalogService.Clear();
        TitleScreenSource source = TitleScreenSource.Read(GameData.File(ConverterInputs.TitleB));
        return (source, TitleScreenAssetWriter.Write(source, TitleExeConstants.Read(GameData.File(ConverterInputs.TitleExe))));
    }

    [Fact]
    public void Every_sprite_record_becomes_a_sprite_the_runtime_loads_with_its_rectangle_and_origin()
    {
        (TitleScreenSource source, TitleScreenAssets assets) = WriteInto(_output);

        Assert.Equal(11, assets.Sprites.Count);
        foreach (TitleSpriteAsset sprite in assets.Sprites)
        {
            var loaded = new SpriteData();
            loaded.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, sprite.RelativePath))));

            Assert.Equal(sprite.Id, loaded.Id);
            Assert.True(TitleBLoader.TryResolveSprite(sprite.Record, source.Atlases, out TitleBSpriteSource origin));
            Assert.Equal((origin.X, origin.Y), (loaded.PositionInTexture.X, loaded.PositionInTexture.Y));
            Assert.Equal(new Microsoft.Xna.Framework.Point(128 - sprite.Record.LocalX, 128 - sprite.Record.LocalY), loaded.Origin);
            Assert.Contains(loaded.SpriteSheetAssetId, assets.TextureIdsByAtlas.Values);
        }
    }

    // Looked at one by one in the images (design of add-casaengine-project-converter, decision 11).
    [Theory]
    [InlineData("title-background-left-0", 256, 240, 256, 240)]
    [InlineData("title-background-right-0", 64, 240, 64, 240)] // The record has 65 columns, the image ends before the last one.
    [InlineData("title-logo-0", 160, 80, 160, 80)]
    [InlineData("title-logo-1", 160, 8, 160, 8)]
    [InlineData("title-logo-2", 160, 8, 160, 8)]
    [InlineData("title-logo-3", 160, 80, 160, 80)]
    [InlineData("title-copyright-0", 160, 40, 161, 40)] // The white line.
    [InlineData("title-copyright-1", 160, 8, 161, 8)] // The white line.
    [InlineData("title-copyright-2", 160, 8, 160, 8)]
    [InlineData("title-copyright-3", 160, 40, 160, 40)]
    [InlineData("title-press-start-0", 160, 16, 160, 16)]
    public void A_sprite_is_whole_but_for_a_stray_line(string name, int width, int height, int screenWidth, int screenHeight)
    {
        (_, TitleScreenAssets assets) = WriteInto(_output);
        TitleSpriteAsset sprite = assets.Sprites.Single(candidate => candidate.Name == name);
        var loaded = new SpriteData();
        loaded.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, sprite.RelativePath))));

        Assert.Equal((width, height), (loaded.PositionInTexture.Width, loaded.PositionInTexture.Height));
        Assert.Equal((screenWidth, screenHeight), (sprite.Size.X, sprite.Size.Y));
    }

    [Theory]
    [InlineData("white", 3)] // Opaque and of one colour: a stray line.
    [InlineData("transparent", 4)]
    [InlineData("half", 4)] // One colour, but not from end to end: the edge of a drawing.
    [InlineData("two colours", 4)]
    public void Only_an_opaque_line_of_one_colour_is_a_stray_line(string line, int expected)
    {
        // 4 x 4 texels, each of its own colour, then the last column, and the same turned for the last row.
        foreach (bool isRow in new[] { false, true })
        {
            byte[] rgba = Enumerable.Range(0, 16).SelectMany(i => new[] { (byte)i, (byte)0, (byte)0, (byte)255 }).ToArray();
            for (int i = 0; i < 4; i++)
            {
                byte[] texel = line switch
                {
                    "transparent" => new byte[4],
                    "half" when i < 2 => new byte[4],
                    "two colours" when i < 2 => new byte[] { 9, 9, 9, 255 },
                    _ => new byte[] { 255, 255, 255, 255 },
                };
                texel.CopyTo(rgba, (isRow ? 12 + i : i * 4 + 3) * 4);
            }

            Microsoft.Xna.Framework.Rectangle sprite = TitleScreenAssetWriter.WithoutStrayLines(
                new PsxImageDecoder.RgbaImage(4, 4, rgba), new Microsoft.Xna.Framework.Rectangle(0, 0, 4, 4));
            Assert.Equal(isRow ? (4, expected) : (expected, 4), (sprite.Width, sprite.Height));
        }
    }

    [Fact]
    public void The_pngs_hold_the_decoded_pixels()
    {
        (TitleScreenSource source, TitleScreenAssets assets) = WriteInto(_output);

        Assert.Equal(new[] { 0, 1 }, assets.TextureIdsByAtlas.Keys.Order());
        foreach ((string name, int atlasIndex) in new[] { ("title-background", 0), ("title-logo-ui", 1) })
        {
            using FileStream stream = File.OpenRead(Path.Combine(_output, TitleScreenAssetWriter.ImagesDirectory, name + ".png"));
            ImageResult png = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
            PsxImageDecoder.RgbaImage expected = source.Atlases[atlasIndex].Image;

            Assert.Equal(expected.Width, png.Width);
            Assert.Equal(expected.Height, png.Height);
            Assert.Equal(expected.Rgba, png.Data);
        }
    }

    // The console's rule: index 144 of the logo CLUT is 0x0000, so its texels are transparent although the index is not 0.
    [Fact]
    public void A_texel_whose_clut_colour_is_0000_is_transparent()
    {
        TitleScreenSource source = TitleScreenSource.Read(GameData.File(ConverterInputs.TitleB));
        byte[] rgba = source.Atlases[1].Image.Rgba;

        int transparent = 0;
        for (int i = 3; i < rgba.Length; i += 4)
        {
            if (rgba[i] == 0)
                transparent++;
        }

        Assert.Equal(26525, transparent);
    }

    // PNGs only: a sprite names its texture by id, and Texture has no constructor taking its own id, so the
    // texture id (and therefore every .sprite) changes from run to run (tasks.md 2.2, open point).
    [Fact]
    public void Two_runs_write_the_same_pngs()
    {
        WriteInto(Path.Combine(_output, "a"));
        WriteInto(Path.Combine(_output, "b"));

        string[] pngs = Directory.GetFiles(Path.Combine(_output, "a", TitleScreenAssetWriter.ImagesDirectory), "*.png");
        Assert.Equal(2, pngs.Length);
        foreach (string file in pngs)
        {
            string other = Path.Combine(_output, "b", TitleScreenAssetWriter.ImagesDirectory, Path.GetFileName(file));
            Assert.Equal(File.ReadAllBytes(file), File.ReadAllBytes(other));
        }
    }
}
