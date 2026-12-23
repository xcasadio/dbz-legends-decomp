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

public sealed class ModeSelectSourceTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-mode-assets-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly ModeSelectSource _source = Read();

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    internal static ModeSelectSource Read() => Read(ModeSelectConstants.Read(GameData.File(ConverterInputs.SelectExe)));

    private static ModeSelectSource Read(ModeSelectConstants constants) => ModeSelectSource.Read(GameData.File(ConverterInputs.UsagiB),
        OptionsScreenSource.Read(GameData.File(ConverterInputs.UsagiB), SelectExeConstants.Read(GameData.File(ConverterInputs.SelectExe))), constants);

    // Read in the emulator with the menu at rest (docs/MODE_SELECT_STUDY.md, 3 and 8).
    [Theory]
    [InlineData("mode-title", 0, 0, 176, 40, 76, 12)]
    [InlineData("mode-row-campaign", 0, 40, 144, 24, 24, 72)]
    [InlineData("mode-row-versus", 0, 64, 144, 24, 24, 104)]
    [InlineData("mode-row-options", 0, 112, 144, 24, 24, 136)]
    [InlineData("mode-panel", 72, 48, 125, 96, 200, 72)]
    [InlineData("mode-portrait-campaign", 0, 0, 80, 48, 224, 96)]
    [InlineData("mode-portrait-versus", 0, 0, 80, 48, 224, 96)]
    [InlineData("mode-portrait-options", 0, 0, 80, 48, 224, 96)]
    [InlineData("menu-band", 9, 0, 59, 240, 40, 0)]
    [InlineData("menu-logo", 72, 7, 159, 39, 160, 192)]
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
        OptionsAssetWriter.Write(_source, OptionsAssetWriter.Write(_source.Options));

        var textureIds = new Dictionary<string, Guid>();
        foreach (OptionsImage image in _source.Images.Concat(_source.Options.Images))
        {
            string path = Path.Combine(_output, TitleScreenAssetWriter.ImagesDirectory, image.Name);
            using FileStream stream = File.OpenRead(path + ".png");
            Assert.Equal(image.Pixels.Rgba, ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha).Data);
            textureIds.Add(image.Name, Guid.Parse((string)JObject.Parse(File.ReadAllText(path + ".texture"))["id"]!));
        }

        // Title, 3 rows, plate, 3 portraits, panel, ball, and the stars in 5 lights.
        Assert.Equal(1 + 3 + 1 + 3 + 1 + 1 + _source.Constants.StarV.Distinct().Count(), _source.Sprites.Count);
        foreach (OptionsSprite sprite in _source.Sprites)
        {
            var loaded = new SpriteData();
            loaded.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, TitleScreenAssetWriter.SpritesDirectory, sprite.Name + ".sprite"))));
            Assert.Equal(sprite.Source, loaded.PositionInTexture);
            Assert.Equal(textureIds[sprite.ImageName], loaded.SpriteSheetAssetId);
        }

        string[] names = _source.Images.Concat(_source.Options.Images).Select(image => image.Name)
            .Concat(_source.Sprites.Concat(_source.Options.Sprites).Select(sprite => sprite.Name)).ToArray();
        Assert.Equal(names.Length, names.Distinct().Count());
    }

    // The USAGI.B viewer decodes one sprite at a time from the same loader; here the sprites are cut from larger images.
    [Fact]
    public void The_texels_are_those_of_the_viewer()
    {
        ModeSelectConstants constants = _source.Constants;
        SelectExeConstants options = _source.Options.Constants;
        UsagiBImages viewer = UsagiBLoader.Load(File.ReadAllBytes(GameData.File(ConverterInputs.UsagiB)), options.LoadTable);

        void Same(string name, string page, string clutX, string clutY, PsxImageDecoder.PsxPixelMode mode, int u, int v)
        {
            OptionsSprite sprite = _source.Sprite(name);
            PsxImageDecoder.RgbaImage expected = viewer.DecodeSprite(new PsxImageDecoder.PsxImageFormat(mode, HardwareTransparency: true),
                constants.Get(page), u, v, sprite.Source.Width, sprite.Source.Height, clutX == "" ? 0 : constants.Get(clutX), constants.Get(clutY));
            Assert.Equal(expected.Rgba, Pixels(sprite));
        }

        Same("mode-title", "sheet.tpage", "sheet.clutX", "sheet.clutY", PsxImageDecoder.PsxPixelMode.Bpp4, 0, 0);
        Same("mode-row-options", "sheet.tpage", "sheet.clutX", "sheet.clutY", PsxImageDecoder.PsxPixelMode.Bpp4, 0, 0x70);
        Same("mode-plate", "sheet.tpage", "sheet.clutX", "sheet.clutY", PsxImageDecoder.PsxPixelMode.Bpp4, 0, 0xd0);
        Same("mode-panel", "panel.tpage", "panel.clutX", "panel.clutY", PsxImageDecoder.PsxPixelMode.Bpp8, 0x48, 0x30);
        Same("mode-portrait-campaign", "portrait.tpage", "", "campaign.portraitClutY", PsxImageDecoder.PsxPixelMode.Bpp8, 0, 0);
        Same("mode-portrait-versus", "portrait.tpage", "", "versus.portraitClutY", PsxImageDecoder.PsxPixelMode.Bpp8, 0, 0x90);
        Same("mode-portrait-options", "portrait.tpage", "", "options.portraitClutY", PsxImageDecoder.PsxPixelMode.Bpp8, 0x50, 0x90);
        Same("mode-ball", "ball.tpage", "", "ball.clutY", PsxImageDecoder.PsxPixelMode.Bpp8, 0, 0x78);
        Same("mode-star-1", "ball.tpage", "", "ball.clutY", PsxImageDecoder.PsxPixelMode.Bpp8, 0x4b, 0x7b);
    }

    private byte[] Pixels(OptionsSprite sprite)
    {
        PsxImageDecoder.RgbaImage image = _source.Images.Concat(_source.Options.Images).Single(candidate => candidate.Name == sprite.ImageName).Pixels;
        return Enumerable.Range(sprite.Source.Top, sprite.Source.Height)
            .SelectMany(y => image.Rgba.Skip((y * image.Width + sprite.Source.Left) * 4).Take(sprite.Source.Width * 4)).ToArray();
    }

    // Ball n has n + 1 stars, all inside its image.
    [Fact]
    public void Every_star_is_on_its_ball()
    {
        Rectangle ball = new(Point.Zero, _source.Sprite("mode-ball").Source.Size);
        for (int index = 0; index < _source.Constants.BallCount; index++)
        {
            Rectangle[] stars = Enumerable.Range(0, index + 1).Select(star => _source.Star(index, star))
                .Select(star => new Rectangle(star.Position, star.Source.Size)).ToArray();
            Assert.All(stars, star => Assert.True(ball.Contains(star), $"ball {index + 1}: {star}"));
            Assert.Equal(stars.Length, stars.Distinct().Count());
        }
    }

    // The images of the entrance, read twice in the emulator: every sprite, on each of the 108 images (study, 8).
    [Fact]
    public void The_entrance_has_the_images_of_the_game()
    {
        ModeSelectMotion motion = _source.Motion;

        Assert.Equal((30, 31, 17), (motion.WallFrames, motion.MoveStart, motion.WallSlides));
        Assert.Equal((-84, 72), (motion.TitleEnd, motion.TitleEndFrame));
        Assert.Equal((-136, 72), (motion.RowEnd, motion.RowEndFrame));
        Assert.Equal((-48, -24, 64), (motion.PanelEnd, motion.PortraitEnd, motion.PanelEndFrame));
        Assert.Equal(new[] { (-110, 68), (-135, 64), (-160, 60) }, motion.TitleCopies);
        Assert.Equal(new[] { (-104, 68), (-44, 60), (16, 52) }, motion.Plates);
        Assert.Equal(new[] { (-72, 60), (-96, 56), (-120, 52) }, motion.PanelCopies);
        Assert.Equal((72, 92, 99), (motion.LogoStart, motion.LogoPlaced, motion.LogoEnd));
        Assert.Equal((-200, 10), (motion.LogoDistance, motion.LogoCopyCount));
        Assert.Equal(0x4000 / (float)0xFEE, motion.LogoStartScale);
        Assert.Equal((100, 108), (motion.FlashStart, motion.EntranceFrames));
        Assert.Equal(new[] { 255, 191, 128, 64 }, _source.FlashLevels);
        Assert.Equal((32, 32), (motion.LeaveFrames, motion.ReturnFrames));
        Assert.Equal((-128, -256, 128), (motion.TitleLeaveDistance, motion.RowLeaveDistance, motion.PanelLeaveDistance));
    }

    [Fact]
    public void A_rectangle_that_leaves_the_image_is_refused()
    {
        // The width of the rows becomes 0x190, wider than a page.
        ExeConstant width = ModeSelectConstants.Table.Single(constant => constant.Name == "row.width");
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.SelectExe));
        exe[(int)(width.Address - 0x80020000) + 0x800 + 1] = 0x01;
        Directory.CreateDirectory(_output);
        string modified = Path.Combine(_output, ConverterInputs.SelectExe);
        File.WriteAllBytes(modified, exe);

        Assert.Throws<InvalidDataException>(() => Read(ModeSelectConstants.Read(modified)));
    }
}
