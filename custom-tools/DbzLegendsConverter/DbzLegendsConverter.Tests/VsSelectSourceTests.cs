using System.Buffers.Binary;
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

public sealed class VsSelectSourceTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-vs-assets-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly VsSelectSource _source = Read(GameData.File(ConverterInputs.SelectExe));

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    private static OptionsScreenSource Options() => OptionsScreenSource.Read(
        GameData.File(ConverterInputs.UsagiB), SelectExeConstants.Read(GameData.File(ConverterInputs.SelectExe)));

    private static VsSelectSource Read(string selectExePath)
        => VsSelectSource.Read(GameData.File(ConverterInputs.UsagiB), Options(), VsSelectConstants.Read(selectExePath));

    // docs/VS_SELECT_STUDY.md, 1 and 2: the study gives the pivots, these are the corners.
    [Theory]
    [InlineData("vs-background", 0, 0, 320, 240, 0, 0)]
    [InlineData("vs-title", 0, 0, 224, 40, 56, 24)]
    [InlineData("vs-row-1p-2p", 0, 0, 152, 24, 88, 88)]
    [InlineData("vs-row-1p-com", 0, 24, 152, 24, 88, 116)]
    [InlineData("vs-row-com-com", 0, 48, 152, 24, 88, 144)]
    [InlineData("vs-panel", 0, 48, 256, 48, 40, 72)]
    [InlineData("vs-plate-1p", 152, 96, 56, 32, 40, 80)]
    [InlineData("vs-plate-2p", 152, 128, 56, 32, 40, 136)]
    [InlineData("vs-plate-com", 105, 16, 56, 32, 40, 136)]
    [InlineData("vs-place-empty", 56, 0, 48, 48, 96, 72)]
    [InlineData("vs-done", 0, 0, 56, 48, 240, 72)]
    [InlineData("vs-start", 0, 0, 256, 48, 32, 96)]
    [InlineData("vs-portrait-01", 0, 0, 48, 48, 96, 72)]
    [InlineData("vs-portrait-09", 288, 48, 48, 48, 96, 72)] // Fifth of the list, image 13.
    public void A_sprite_has_the_rectangle_and_the_place_of_the_game(string name, int x, int y, int width, int height, int left, int top)
    {
        OptionsSprite sprite = _source.Sprite(name);

        Assert.Equal(new Rectangle(x, y, width, height), sprite.Source);
        Assert.Equal(new Point(left, top), sprite.Position);
    }

    [Fact]
    public void The_places_make_two_rows_on_their_panels()
    {
        Assert.Equal(3, _source.PlaceCount);
        Assert.Equal(new[] { 96, 144, 192, 240 }, Enumerable.Range(0, 4).Select(column => _source.PlacePosition(0, column).X));
        Assert.Equal((72, 128), (_source.PlacePosition(0, 0).Y, _source.PlacePosition(1, 0).Y));
        Assert.Equal((new Point(40, 72), new Point(40, 128)), (_source.PanelPosition(0), _source.PanelPosition(1)));
        Assert.Equal((new Point(40, 80), new Point(40, 136)), (_source.PlatePosition(0), _source.PlatePosition(1)));
        Assert.Equal(128, _source.DimmedLevel);
    }

    [Fact]
    public void Each_fighter_of_the_list_has_its_own_portrait()
    {
        OptionsSprite[] portraits = _source.Constants.Fighters.Select(fighter => _source.Sprite(VsSelectSource.PortraitName(fighter))).ToArray();

        Assert.Equal(35, portraits.Length);
        Assert.Equal(35, portraits.Select(portrait => Convert.ToHexString(Pixels(portrait))).Distinct().Count());
    }

    // VS.EXE shows the same characters with FACE.B, a file USAGI.B does not share: 0x1000 bytes a fighter, a palette then
    // the images. Number 37 is the one exception, on the disc itself: same palette, but 14 texels of the chin are retouched.
    [Fact]
    public void Each_portrait_is_the_face_the_battle_shows_for_the_same_number()
    {
        byte[] faces = File.ReadAllBytes(GameData.File(Path.Combine("CHR_DATA", "FACE.B")));
        var different = new List<(int Fighter, int Texels)>();
        foreach (int fighter in _source.Constants.Fighters)
        {
            ReadOnlySpan<byte> face = faces.AsSpan((fighter - 1) * 0x1000, 0x1000);
            var palette = new ushort[16];
            for (int i = 0; i < palette.Length; i++)
                palette[i] = BinaryPrimitives.ReadUInt16LittleEndian(face[(i * 2)..]);
            PsxImageDecoder.RgbaImage image = PsxImageDecoder.DecodeToRgba(face[0x20..], new PsxImageDecoder.PsxImageLayout(12, 48),
                new PsxImageDecoder.PsxImageFormat(PsxImageDecoder.PsxPixelMode.Bpp4, HardwareTransparency: true), new PsxImageDecoder.PsxClut(palette, 16));
            int texels = Colors(image.Rgba).Zip(Colors(Pixels(_source.Sprite(VsSelectSource.PortraitName(fighter))))).Count(pair => pair.First != pair.Second);
            if (texels > 0)
                different.Add((fighter, texels));
        }

        Assert.Equal(new[] { (37, 14) }, different);
    }

    // The USAGI.B viewer decodes one sprite at a time from the same loader; here the sprites are cut from larger images.
    [Fact]
    public void The_texels_are_those_of_the_viewer()
    {
        UsagiBImages viewer = UsagiBLoader.Load(File.ReadAllBytes(GameData.File(ConverterInputs.UsagiB)), Options().Constants.LoadTable);

        void Same(string name, int u, int v, int clutY)
        {
            OptionsSprite sprite = _source.Sprite(name);
            Assert.Equal(viewer.DecodeSprite(new PsxImageDecoder.PsxImageFormat(PsxImageDecoder.PsxPixelMode.Bpp4, HardwareTransparency: true),
                0xD, u, v, sprite.Source.Width, sprite.Source.Height, 0x170, clutY).Rgba, Pixels(sprite));
        }

        Same("vs-title", 0, 0, 0x1FD);
        Same("vs-row-com-com", 0, 0xE8, 0x1FD);
        Same("vs-panel", 0, 0x88, 0x1F9);
        Same("vs-plate-1p", 0x98, 0xB8, 0x1F9);
        Same("vs-plate-2p", 0x98, 0xD8, 0x1F9);
        Same("vs-plate-com", 0x69, 0x68, 0x1F9);
        Same("vs-place-empty", 0x38, 0x58, 0x1F9);
        Same("vs-done", 0, 0x58, 0x1F9);
        Same("vs-start", 0, 0x28, 0x1FF);
    }

    [Fact]
    public void Every_image_and_sprite_is_written_and_loads_with_the_engine()
    {
        Directory.CreateDirectory(_output);
        EngineEnvironment.ProjectPath = _output;
        EditorAssetCatalogService.Clear();
        OptionsAssetWriter.Write(_source.Images, _source.Sprites);

        var textureIds = new Dictionary<string, Guid>();
        foreach (OptionsImage image in _source.Images)
        {
            string path = Path.Combine(_output, TitleScreenAssetWriter.ImagesDirectory, image.Name);
            using FileStream stream = File.OpenRead(path + ".png");
            Assert.Equal(image.Pixels.Rgba, ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha).Data);
            textureIds.Add(image.Name, Guid.Parse((string)JObject.Parse(File.ReadAllText(path + ".texture"))["id"]!));
        }

        // Background, title, 3 rows, panel, 3 plates, empty place, 設定終了, バトルスタート, and the portraits.
        Assert.Equal(1 + 1 + 3 + 1 + 3 + 1 + 1 + 1 + 35, _source.Sprites.Count);
        Assert.Equal(_source.Sprites.Count, _source.Sprites.Select(sprite => sprite.Name).Distinct().Count());
        foreach (OptionsSprite sprite in _source.Sprites)
        {
            var loaded = new SpriteData();
            loaded.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, TitleScreenAssetWriter.SpritesDirectory, sprite.Name + ".sprite"))));
            Assert.Equal(sprite.Source, loaded.PositionInTexture);
            Assert.Equal(textureIds[sprite.ImageName], loaded.SpriteSheetAssetId);
        }
    }

    // The upper half of the instruction does not change, so only the use of the value can refuse it.
    [Theory]
    [InlineData("background.rightWidth", 0x30, "does not cover")]
    [InlineData("row.count", 4, "instead of 3")]
    [InlineData("row.stepV", 0x20, "instead of 3")]
    [InlineData("empty.clutY", 0x1fa, "colours of the panels")]
    [InlineData("place.size", 0x20, "characters need")]
    [InlineData("input.repeatDelay", 0xe, "input.repeatDelay")]
    public void A_value_the_menus_cannot_use_is_refused(string name, int value, string message)
    {
        ExeConstant constant = VsSelectConstants.Table.Single(candidate => candidate.Name == name);
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.SelectExe));
        BinaryPrimitives.WriteUInt16LittleEndian(exe.AsSpan((int)(constant.Address - 0x80020000) + 0x800), (ushort)value);
        Directory.CreateDirectory(_output);
        string modified = Path.Combine(_output, ConverterInputs.SelectExe);
        File.WriteAllBytes(modified, exe);

        Assert.Contains(message, Assert.Throws<InvalidDataException>(() => Read(modified)).Message);
    }

    private byte[] Pixels(OptionsSprite sprite)
    {
        PsxImageDecoder.RgbaImage image = _source.Images.Single(candidate => candidate.Name == sprite.ImageName).Pixels;
        return Enumerable.Range(sprite.Source.Top, sprite.Source.Height)
            .SelectMany(y => image.Rgba.Skip((y * image.Width + sprite.Source.Left) * 4).Take(sprite.Source.Width * 4)).ToArray();
    }

    // Red, green and blue of the texels that are not transparent.
    private static IEnumerable<(byte, byte, byte)?> Colors(byte[] rgba)
        => Enumerable.Range(0, rgba.Length / 4).Select(i => rgba[i * 4 + 3] == 0 ? default((byte, byte, byte)?) : (rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]));
}
