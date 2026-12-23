using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;
using DbzLegendsConverter;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using StbImageSharp;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class VsResultSourceTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-vs-result-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly VsResultSource _source = VsResultSource.Read(GameData.File(ConverterInputs.VsExtB));

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    [Theory]
    [InlineData("vs-result-background", 0, 0, 320, 240)]
    [InlineData(VsResultSource.Player1Sprite, 134, 72, 72, 48)]
    [InlineData(VsResultSource.Player2Sprite, 134, 72, 72, 48)]
    [InlineData(VsResultSource.ComSprite, 112, 72, 96, 48)]
    [InlineData(VsResultSource.WinSprite, 96, 120, 128, 48)]
    public void Each_sprite_has_its_place_on_the_screen(string name, int x, int y, int width, int height)
    {
        OptionsSprite sprite = _source.Sprites.Single(candidate => candidate.Name == name);

        Assert.Equal((new Point(x, y), new Point(width, height)), (sprite.Position, sprite.Source.Size));
    }

    [Fact]
    public void Every_image_and_sprite_is_written_and_loads_with_the_engine()
    {
        Directory.CreateDirectory(_output);
        EngineEnvironment.ProjectPath = _output;
        EditorAssetCatalogService.Clear();
        OptionsAssetWriter.Write(_source.Images, _source.Sprites);

        foreach (OptionsImage image in _source.Images)
        {
            using FileStream stream = File.OpenRead(Path.Combine(_output, TitleScreenAssetWriter.ImagesDirectory, image.Name + ".png"));
            Assert.Equal(image.Pixels.Rgba, ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha).Data);
        }

        Assert.Equal(5, _source.Sprites.Count);
        foreach (OptionsSprite sprite in _source.Sprites)
        {
            var loaded = new SpriteData();
            loaded.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, TitleScreenAssetWriter.SpritesDirectory, sprite.Name + ".sprite"))));
            Assert.Equal(sprite.Source, loaded.PositionInTexture);
        }
    }
}
