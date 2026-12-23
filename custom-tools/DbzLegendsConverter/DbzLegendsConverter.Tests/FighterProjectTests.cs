using CasaEngine.Framework.Assets.Sprites;
using DbzLegendsConverter;
using Microsoft.Xna.Framework;
using PsxFormats.Tests;
using PsxTools;
using StbImageSharp;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class FighterProjectTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    public static TheoryData<string> Codes => new(
        VsExeConstants.Read(GameData.File(ConverterInputs.VsExe)).FighterFiles.Distinct()
            .Select(file => Path.GetFileNameWithoutExtension(file).ToLowerInvariant()));

    private FighterSource Fighter(string code) => project.Fighters.Single(fighter => fighter.Code == code);

    private static IEnumerable<FighterPicture> Pictures(FighterSource fighter)
        => fighter.Animations.SelectMany(animation => animation.Views).SelectMany(view => view);

    private SpriteData Sprite(string code, FighterPicture picture)
    {
        var sprite = new SpriteData();
        sprite.Load(project.Json(FighterWriter.PathOf(code, FighterWriter.SpriteName(code, picture) + ".sprite")));
        return sprite;
    }

    private ImageResult Sheet(string code)
    {
        using FileStream stream = File.OpenRead(Path.Combine(project.Output, FighterWriter.PathOf(code, code + ".png")));
        return ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
    }

    private static byte[] Pixels(byte[] rgba, int width, Rectangle area)
        => Enumerable.Range(area.Top, area.Height).SelectMany(y => rgba.AsSpan((y * width + area.X) * 4, area.Width * 4).ToArray()).ToArray();

    [Theory]
    [MemberData(nameof(Codes))]
    public void Each_sprite_has_the_pixels_of_the_archive_without_the_last_row_and_column(string code)
    {
        ImageResult sheet = Sheet(code);
        foreach (FighterPicture picture in Pictures(Fighter(code)))
        {
            SpriteData sprite = Sprite(code, picture);
            PsxImageDecoder.RgbaImage stored = picture.Image;

            Assert.Equal((stored.Width - 1, stored.Height - 1), (sprite.PositionInTexture.Width, sprite.PositionInTexture.Height));
            Assert.Equal(
                Pixels(stored.Rgba, stored.Width, new Rectangle(0, 0, stored.Width - 1, stored.Height - 1)),
                Pixels(sheet.Data, sheet.Width, sprite.PositionInTexture));
            Assert.Equal(new Point(128 - picture.Group.LocalX, 128 - picture.Group.LocalY), sprite.Origin);
            Assert.Equal(FighterWriter.PathOf(code, code + ".texture"), project.Files[sprite.SpriteSheetAssetId]);
            Assert.Equal(FighterWriter.PathOf(code, sprite.Name + ".sprite"), project.Files[sprite.Id]);
        }
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void The_pictures_of_a_sheet_are_apart_and_all_different(string code)
    {
        ImageResult sheet = Sheet(code);
        Rectangle[] places = Pictures(Fighter(code)).Select(picture => Sprite(code, picture).PositionInTexture).Distinct().ToArray();

        Assert.InRange(places.Length, 1, 30);
        Assert.Equal(places.Length, places.Select(place => Convert.ToHexString(Pixels(sheet.Data, sheet.Width, place))).Distinct().Count());
        Assert.All(places, place => Assert.True(new Rectangle(0, 0, sheet.Width, sheet.Height).Contains(place)));
        for (int i = 0; i < places.Length; i++)
        {
            var around = new Rectangle(places[i].X - 1, places[i].Y - 1, places[i].Width + 2, places[i].Height + 2);
            for (int j = i + 1; j < places.Length; j++)
                Assert.False(around.Intersects(places[j]));
        }

        // Everything outside the pictures is transparent.
        for (int y = 0; y < sheet.Height; y++)
        {
            for (int x = 0; x < sheet.Width; x++)
            {
                if (!places.Any(place => place.Contains(x, y)))
                    Assert.Equal(0, sheet.Data[(y * sheet.Width + x) * 4 + 3]);
            }
        }
    }

    [Fact]
    public void The_fighters_have_36_sheets_and_900_sprites()
    {
        Assert.Equal(36, project.Files.Values.Count(file => file.StartsWith(FighterWriter.Directory) && file.EndsWith(".texture")));
        Assert.Equal(900, project.Files.Values.Count(file => file.StartsWith(FighterWriter.Directory) && file.EndsWith(".sprite")));
    }
}
