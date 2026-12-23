using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;
using DbzLegendsConverter;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using PsxTools;
using StbImageSharp;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class OptionsAssetWriterTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-options-assets-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly OptionsScreenSource _source = OptionsScreenSource.Read(
        GameData.File(ConverterInputs.UsagiB), SelectExeConstants.Read(GameData.File(ConverterInputs.SelectExe)));

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    // The final places of RunOptionsScreen, from the centre (160, 120), minus the pivot (docs/OPTIONS_AND_SAVE_STUDY.md, 1.5).
    [Theory]
    [InlineData("options-background", 0, 0, 320, 240, 0, 0)]
    [InlineData("options-title", 0, 0, 136, 32, 32, 16)]
    [InlineData("options-label-music", 112, 96, 80, 16, 32, 64)]
    [InlineData("options-label-save-load", 112, 144, 80, 16, 32, 160)]
    [InlineData("options-value-stereo", 0, 208, 88, 16, 120, 64)]
    [InlineData("options-value-potara", 112, 80, 56, 16, 248, 96)]
    [InlineData("options-value-load", 136, 16, 56, 16, 180, 160)]
    [InlineData("options-choice-stereo", 88, 208, 80, 16, 128, 64)]
    [InlineData("options-choice-potara", 168, 80, 56, 16, 253, 96)]
    [InlineData("options-choice-player2", 32, 240, 32, 16, 188, 128)]
    [InlineData("buttons-header", 112, 128, 80, 16, 32, 16)]
    [InlineData("buttons-gamepad", 0, 0, 127, 79, 176, 104)]
    [InlineData("button-action-change-view", 0, 192, 112, 16, 32, 36)]
    [InlineData("message-cancel", 88, 32, 136, 16, 96, 140)]
    public void A_sprite_has_the_rectangle_and_the_place_of_the_game(string name, int x, int y, int width, int height, int left, int top)
    {
        OptionsSprite sprite = _source.Sprite(name);

        Assert.Equal(new Rectangle(x, y, width, height), sprite.Source);
        Assert.Equal(new Point(left, top), sprite.Position);
    }

    [Fact]
    public void Every_image_and_sprite_is_written_and_loads_with_the_engine()
    {
        Directory.CreateDirectory(_output);
        EngineEnvironment.ProjectPath = _output;
        EditorAssetCatalogService.Clear();
        OptionsAssetWriter.Write(_source);

        var textureIds = new Dictionary<string, Guid>();
        foreach (OptionsImage image in _source.Images)
        {
            string path = Path.Combine(_output, TitleScreenAssetWriter.ImagesDirectory, image.Name);
            using FileStream stream = File.OpenRead(path + ".png");
            Assert.Equal(image.Pixels.Rgba, ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha).Data);
            textureIds.Add(image.Name, Guid.Parse((string)JObject.Parse(File.ReadAllText(path + ".texture"))["id"]!));
        }

        // A screen names its images by their catalog name, so no image shares the name of a sprite.
        Assert.Empty(_source.Images.Select(image => image.Name).Intersect(_source.Sprites.Select(sprite => sprite.Name)));

        // Background, title, 4 labels, 9 values, 9 chosen values, header, 2 players, 11 actions, gamepad, 9 message parts.
        Assert.Equal(48, _source.Sprites.Count);
        Assert.Equal(48, _source.Sprites.Select(sprite => sprite.Name).Distinct().Count());
        foreach (OptionsSprite sprite in _source.Sprites)
        {
            var loaded = new SpriteData();
            loaded.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, TitleScreenAssetWriter.SpritesDirectory, sprite.Name + ".sprite"))));
            Assert.Equal(sprite.Source, loaded.PositionInTexture);
            Assert.Equal(textureIds[sprite.ImageName], loaded.SpriteSheetAssetId);
        }
    }

    [Fact]
    public void A_position_table_that_leaves_the_image_is_refused()
    {
        // The width of the title becomes 0x188, wider than the sheet: 0x8002B610, "ori v0,zero,0x88".
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.SelectExe));
        Assert.Equal(0x88, exe[0xBE10]);
        exe[0xBE11] = 0x01;
        Directory.CreateDirectory(_output);
        string modified = Path.Combine(_output, ConverterInputs.SelectExe);
        File.WriteAllBytes(modified, exe);

        var exception = Assert.Throws<InvalidDataException>(
            () => OptionsScreenSource.Read(GameData.File(ConverterInputs.UsagiB), SelectExeConstants.Read(modified)));
        Assert.Contains("options-title", exception.Message);
    }
}
