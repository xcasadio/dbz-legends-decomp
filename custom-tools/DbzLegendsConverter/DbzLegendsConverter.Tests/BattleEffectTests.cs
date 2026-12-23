using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class BattleEffectTests
{
    private static readonly IReadOnlyList<BattleEffect> Effects = BattleEffect.ReadAll(GameData.File(ConverterInputs.VsExe));
    private static readonly EffectPictures Pictures =
        EffectPictureLoader.Read(File.ReadAllBytes(GameData.File(ConverterInputs.EffectPicture)), ConverterInputs.EffectPicture);

    private static BattleEffect Effect(string name) => Effects.Single(effect => effect.Name == name);

    private static BattleEffectSheet Sheet(string name)
    {
        BattleEffect effect = Effect(name);
        return BattleEffectSheet.Build(effect, Pictures, effect.Definition.Pictures.Concat(effect.Definition.Loop).ToArray());
    }

    private static IEnumerable<(int X, int Y, byte Red, byte Green, byte Blue, byte Alpha)> Pixels(PsxImageDecoder.RgbaImage image)
        => Enumerable.Range(0, image.Width * image.Height).Select(i => (
            i % image.Width, i / image.Width, image.Rgba[i * 4], image.Rgba[i * 4 + 1], image.Rgba[i * 4 + 2], image.Rgba[i * 4 + 3]));

    // The pictures of the sequence, the steps the game shows, and the size of a cell in pixels with its margins.
    [Theory]
    [InlineData("hit", 3, 3, 26, 28)]
    [InlineData("guarded-hit", 3, 3, 18, 18)]
    [InlineData("ki-blast-front", 6, 5, 18, 18)]
    [InlineData("ki-blast-side", 6, 5, 18, 18)]
    [InlineData("charge-flame", 9, 9, 90, 178)]
    [InlineData("attack-smoke", 7, 7, 52, 50)]
    [InlineData("charge-spark-1", 3, 3, 50, 34)]
    [InlineData("charge-spark-2", 2, 3, 34, 34)]
    [InlineData("heavy-hit", 5, 5, 78, 50)]
    [InlineData("dust", 4, 6, 18, 34)]
    [InlineData("side-dust", 4, 6, 50, 18)]
    [InlineData("blast-impact", 7, 7, 58, 50)]
    [InlineData("combo-hit", 4, 4, 66, 50)]
    [InlineData("speed-lines", 1, 4, 42, 50)]
    [InlineData("hand-glow", 4, 3, 34, 34)]
    public void The_pictures_are_those_of_the_game(string name, int pictures, int steps, int width, int height)
    {
        BattleEffectSheet sheet = Sheet(name);

        Assert.Equal(pictures, Effect(name).Sequence.Count);
        Assert.Equal((steps, width, height), (sheet.CellCount, sheet.CellWidth, sheet.CellHeight));
    }

    [Theory]
    [InlineData("hit", 1, 2, 2)]
    [InlineData("combo-hit", 4, 3, 3, 3)]
    [InlineData("hand-glow", 2, 2, 2, 1)]
    public void A_picture_keeps_all_its_parts(string name, params int[] parts)
        => Assert.Equal(parts, Effect(name).Sequence.Select(picture => picture.Count));

    [Fact]
    public void Only_the_flame_is_translucent_and_only_the_glow_is_additive()
    {
        foreach (BattleEffect effect in Effects)
        {
            BattleEffectSheet sheet = Sheet(effect.Name);
            var alphas = Pixels(sheet.Image).ToLookup(pixel => pixel.Alpha);

            Assert.Subset(new HashSet<byte> { 0, 128, 255 }, alphas.Select(alpha => alpha.Key).ToHashSet());
            if (effect.Name == BattleEffect.ChargeFlame)
                Assert.True(alphas[128].Count() > alphas[255].Count());
            else
                // The sparks have a stray pixel in some pictures.
                Assert.InRange(alphas[128].Count(), 0, effect.Name.StartsWith("charge-spark") ? sheet.CellCount : 0);
            Assert.Equal(effect.Name == BattleEffect.HandGlow, sheet.IsAdditive);
        }
    }

    [Fact]
    public void A_transparent_pixel_is_black_and_a_cell_has_an_empty_border()
    {
        foreach (BattleEffect effect in Effects)
        {
            BattleEffectSheet sheet = Sheet(effect.Name);
            foreach ((int x, int y, byte red, byte green, byte blue, byte alpha) in Pixels(sheet.Image))
            {
                if (alpha == 0)
                    Assert.Equal((0, 0, 0), (red, green, blue));
                if (x % sheet.CellWidth is 0 || x % sheet.CellWidth == sheet.CellWidth - 1 || y == 0 || y == sheet.CellHeight - 1)
                    Assert.Equal(0, alpha);
            }
        }
    }

    [Fact]
    public void Colours_are_multiplied_by_their_alpha_for_the_particles()
    {
        BattleEffectSheet sheet = Sheet(BattleEffect.ChargeFlame);
        PsxImageDecoder.RgbaImage image = sheet.Premultiplied();

        foreach (((_, _, byte red, _, _, byte alpha), (_, _, byte result, _, _, byte resultAlpha)) in Pixels(sheet.Image).Zip(Pixels(image)))
            Assert.Equal((red * alpha / 255, alpha), (result, resultAlpha));
    }

    [Fact]
    public void The_heavy_hit_is_turned_to_the_right()
    {
        BattleEffectSheet sheet = Sheet(BattleEffect.HeavyHit);
        int[] columns = Pixels(sheet.Image).Where(pixel => pixel.Alpha > 0).Select(pixel => pixel.X % sheet.CellWidth - sheet.CellWidth / 2).ToArray();

        Assert.True(columns.Max() > 30, $"{columns.Max()}");
        Assert.True(columns.Min() > -10, $"{columns.Min()}");
    }

    // A made-up page with the colour numbers 1 and 2 side by side.
    [Theory]
    [InlineData(0, 0x1000)]
    [InlineData(0x400, 0x1000)]
    [InlineData(0, 0x2000)]
    public void A_part_is_turned_and_scaled_around_the_origin(int rotation, int scale)
    {
        var page = new byte[EffectPictureLoader.Size * EffectPictureLoader.Size];
        (page[0], page[1]) = (1, 2);
        var colors = new ushort[EffectPictureLoader.PaletteCount * EffectPictureLoader.ColorCount];
        (colors[1], colors[2]) = (0x001F, 0x03E0);
        var sources = new EffectPictures(page, page, new PsxImageDecoder.PsxClut(colors, EffectPictureLoader.ColorCount));
        var part = new BattleEffectPart(new SpriteGroupPart(1, 0, 0, 128, 128, 0x6A, 2, 1, rotation, scale, scale), 0);
        var effect = new BattleEffect(new BattleEffectDefinition("made-up", 0, 0, [0], [], ""), [[part]]);

        BattleEffectSheet sheet = BattleEffectSheet.Build(effect, sources, [0]);
        var pixels = Pixels(sheet.Image).ToArray();

        // From the middle of the cell, which is the origin of the effect.
        int middleX = sheet.CellWidth / 2, middleY = sheet.CellHeight / 2;
        var red = pixels.First(pixel => pixel.Red == 255);
        var green = pixels.First(pixel => pixel.Green == 255);
        int size = scale / 0x1000;
        (int X, int Y) expectedGreen = rotation == 0 ? (size, 0) : (-1, size);
        Assert.Equal(rotation == 0 ? (0, 0) : (-1, 0), (red.X - middleX, red.Y - middleY));
        Assert.Equal(expectedGreen, (green.X - middleX, green.Y - middleY));
        Assert.Equal(2 * size * size, pixels.Count(pixel => pixel.Alpha == 255));
    }

    [Fact]
    public void A_modified_stream_is_refused_with_its_address()
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.VsExe));
        // The sequence of the impact of a blast.
        file[0x80021898 + 8 - 0x80020000 + 0x800]++;
        string path = Path.Combine(Path.GetTempPath(), $"dbz-effect-{Guid.NewGuid():N}.exe");
        File.WriteAllBytes(path, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => BattleEffect.ReadAll(path));
            Assert.Contains("blast-impact", exception.Message);
            Assert.Contains("0x800218A0", exception.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
