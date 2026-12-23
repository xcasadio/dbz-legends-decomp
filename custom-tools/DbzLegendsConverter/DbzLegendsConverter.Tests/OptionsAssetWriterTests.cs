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
    [InlineData("buttons-defaults", 0, 0, 80, 16, 32, 223)]
    [InlineData("menu-band", 9, 0, 59, 240, 40, 0)]
    [InlineData("menu-logo", 72, 7, 160, 40, 160, 192)]
    [InlineData("buttons-gamepad", 0, 0, 128, 80, 176, 104)]
    [InlineData("button-action-change-view", 0, 192, 112, 16, 32, 36)]
    [InlineData("message-cancel", 88, 32, 136, 16, 96, 140)]
    public void A_sprite_has_the_rectangle_and_the_place_of_the_game(string name, int x, int y, int width, int height, int left, int top)
    {
        OptionsSprite sprite = _source.Sprite(name);

        Assert.Equal(new Rectangle(x, y, width, height), sprite.Source);
        Assert.Equal(new Point(left, top), sprite.Position);
    }

    // How many texels show in the last column and in the last row, which the console does not draw. Those of the logo end the
    // outline of its Z; the row of the page that belongs to another picture starts two rows lower.
    [Theory]
    [InlineData("menu-logo", 0, 3, 0)]
    [InlineData("menu-logo", 2, 1, 136)]
    [InlineData("menu-band", 0, 240, 59)]
    [InlineData("buttons-gamepad", 0, 0, 0)]
    public void A_sprite_keeps_its_last_column_and_row_and_takes_nothing_of_its_neighbours(string name, int further, int column, int row)
    {
        OptionsSprite sprite = _source.Sprite(name);
        PsxImageDecoder.RgbaImage image = _source.Images.Single(candidate => candidate.Name == sprite.ImageName).Pixels;
        bool Shows(int x, int y) => image.Rgba[(y * image.Width + x) * 4 + 3] != 0;

        Rectangle source = sprite.Source;
        Assert.Equal(column, Enumerable.Range(source.Top, source.Height).Count(y => Shows(source.Right - 1 + further, y)));
        Assert.Equal(row, Enumerable.Range(source.Left, source.Width).Count(x => Shows(x, source.Bottom - 1 + further)));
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

        // Background, band, logo, title, 4 labels, 9 values, 9 chosen values, header, 2 players, 11 actions, defaults, gamepad, 9 message parts.
        Assert.Equal(51, _source.Sprites.Count);
        Assert.Equal(51, _source.Sprites.Select(sprite => sprite.Name).Distinct().Count());
        foreach (OptionsSprite sprite in _source.Sprites)
        {
            var loaded = new SpriteData();
            loaded.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, TitleScreenAssetWriter.SpritesDirectory, sprite.Name + ".sprite"))));
            Assert.Equal(sprite.Source, loaded.PositionInTexture);
            Assert.Equal(textureIds[sprite.ImageName], loaded.SpriteSheetAssetId);
        }
    }

    // The characters 初期 are ours, 設定 and the frame are the game's.
    [Fact]
    public void The_defaults_label_keeps_the_frame_and_the_last_two_characters_of_the_game()
    {
        PsxImageDecoder.RgbaImage sheet = _source.Images.Single(image => image.Name == OptionsScreenSource.SheetImage).Pixels;
        PsxImageDecoder.RgbaImage label = _source.Images.Single(image => image.Name == OptionsScreenSource.DefaultsImage).Pixels;
        Rectangle game = _source.Sprite("options-label-buttons").Source;

        Assert.Equal((80, 16), (label.Width, label.Height));
        byte[] ink = sheet.Rgba.AsSpan((game.Y * sheet.Width + game.X) * 4, 4).ToArray();
        int drawn = 0;
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 80; x++)
            {
                byte[] pixel = label.Rgba.AsSpan((y * 80 + x) * 4, 4).ToArray();
                if (x is 0 or >= 39 || y is < 2 or >= 14)
                    Assert.Equal(sheet.Rgba.AsSpan(((game.Y + y) * sheet.Width + game.X + x) * 4, 4).ToArray(), pixel);
                else if (pixel.SequenceEqual(ink))
                    drawn++;
            }
        }

        Assert.Equal(189, drawn);
    }

    [Fact]
    public void The_license_of_the_font_goes_with_the_project()
    {
        Directory.CreateDirectory(_output);
        EngineEnvironment.ProjectPath = _output;
        EditorAssetCatalogService.Clear();
        OptionsAssetWriter.Write(_source);

        string license = File.ReadAllText(Path.Combine(_output, DefaultsLabel.LicenseRelativePath));
        Assert.StartsWith("Copyright 2021 The Yuji Project Authors", license);
        Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", license);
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
