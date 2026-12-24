using CasaEngine.Framework.Assets.Animations;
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
    public void Each_sprite_has_all_the_pixels_of_the_archive(string code)
    {
        ImageResult sheet = Sheet(code);
        foreach (FighterPicture picture in Pictures(Fighter(code)))
        {
            SpriteData sprite = Sprite(code, picture);
            PsxImageDecoder.RgbaImage stored = picture.Image;

            Assert.Equal((stored.Width, stored.Height), (sprite.PositionInTexture.Width, sprite.PositionInTexture.Height));
            Assert.Equal(stored.Rgba, Pixels(sheet.Data, sheet.Width, sprite.PositionInTexture));
            Assert.Equal(new Point(128 - picture.Group.LocalX, 128 - picture.Group.LocalY), sprite.Origin);
            Assert.Equal(FighterWriter.PathOf(code, code + ".texture"), project.Files[sprite.SpriteSheetAssetId]);
            Assert.Equal(FighterWriter.PathOf(code, sprite.Name + ".sprite"), project.Files[sprite.Id]);
        }
    }

    // The sheets keep the last row and column, that the console never showed: they must hold the drawing and nothing else.
    [Theory]
    [MemberData(nameof(Codes))]
    public void The_last_row_and_column_of_each_picture_belong_to_the_drawing(string code)
        // The blows are drawn with several hands and feet apart from the body, up to the edge: only the other pictures can tell.
        => Assert.All(Fighter(code).Animations.Where(animation => FighterMeleeAnimations.Definitions.All(melee => melee.Name != animation.Name))
            .SelectMany(animation => animation.Views).SelectMany(view => view), picture => Assert.False(
            HasStrayEdge(picture.Image), $"view {picture.View}, image {picture.Frame.Image}"));

    // Negative control: a white line under the feet, as under the copyright of the title screen, and a piece of a neighbour.
    [Theory]
    [InlineData(10, 63, 40, 1)]
    [InlineData(63, 10, 1, 40)]
    [InlineData(0, 61, 4, 3)]
    [InlineData(61, 0, 3, 4)]
    public void A_line_or_a_piece_of_a_neighbour_on_the_edge_is_found(int left, int top, int width, int height)
    {
        PsxImageDecoder.RgbaImage picture = Pictures(Fighter("gkn")).First().Image;
        Assert.Equal((64, 64), (picture.Width, picture.Height));
        byte[] rgba = [.. picture.Rgba];
        for (int y = top; y < top + height; y++)
            rgba.AsSpan((y * picture.Width + left) * 4, width * 4).Fill(255);

        Assert.True(HasStrayEdge(new PsxImageDecoder.RgbaImage(picture.Width, picture.Height, rgba)));
    }

    // On the last row or column: a small piece apart from the drawing, or more than one pixel that nothing prolongs inwards.
    private static bool HasStrayEdge(PsxImageDecoder.RgbaImage image)
    {
        bool Visible(int x, int y)
            => x >= 0 && y >= 0 && x < image.Width && y < image.Height && image.Rgba[(y * image.Width + x) * 4 + 3] != 0;

        int lonelyInRow = Enumerable.Range(0, image.Width).Count(x => Visible(x, image.Height - 1)
            && !Enumerable.Range(x - 1, 3).Any(near => Visible(near, image.Height - 2)));
        int lonelyInColumn = Enumerable.Range(0, image.Height).Count(y => Visible(image.Width - 1, y)
            && !Enumerable.Range(y - 1, 3).Any(near => Visible(image.Width - 2, near)));
        if (lonelyInRow > 1 || lonelyInColumn > 1)
            return true;

        var pieces = new List<(int Size, bool OnEdge)>();
        var seen = new HashSet<(int X, int Y)>();
        var next = new Queue<(int X, int Y)>();
        for (int start = 0; start < image.Width * image.Height; start++)
        {
            (int X, int Y) first = (start % image.Width, start / image.Width);
            if (!Visible(first.X, first.Y) || !seen.Add(first))
                continue;

            int size = 0;
            bool onEdge = false;
            next.Enqueue(first);
            while (next.TryDequeue(out (int X, int Y) pixel))
            {
                size++;
                onEdge |= pixel.X == image.Width - 1 || pixel.Y == image.Height - 1;
                for (int i = 0; i < 9; i++)
                {
                    (int X, int Y) near = (pixel.X + i % 3 - 1, pixel.Y + i / 3 - 1);
                    if (Visible(near.X, near.Y) && seen.Add(near))
                        next.Enqueue(near);
                }
            }

            pieces.Add((size, onEdge));
        }

        return pieces.Any(piece => piece.OnEdge && piece.Size * 2 < pieces.Sum(other => other.Size));
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void The_pictures_of_a_sheet_are_apart_and_all_different(string code)
    {
        ImageResult sheet = Sheet(code);
        Rectangle[] places = Pictures(Fighter(code)).Select(picture => Sprite(code, picture).PositionInTexture).Distinct().ToArray();

        // Each drawing is there once: several views share some poses.
        Assert.Equal(Pictures(Fighter(code)).Select(picture => $"{picture.Image.Width}:{Convert.ToHexString(picture.Image.Rgba)}").Distinct().Count(), places.Length);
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

    // 59.826 / 3 steps per second.
    [Theory]
    [MemberData(nameof(Codes))]
    public void Each_animation_plays_its_pictures_in_seconds_and_starts_again_when_it_loops(string code)
    {
        const double step = 3 / 59.826;
        foreach (FighterAnimation source in Fighter(code).Animations)
        {
            for (int view = 0; view < source.Views.Count; view++)
            {
                IReadOnlyList<FighterPicture> pictures = source.Views[view];
                var data = new Animation2dData();
                data.Load(project.Json(FighterWriter.PathOf(code, FighterWriter.AnimationName(code, source.Name, view) + ".anim2d")));

                Assert.Equal(source.Loops ? AnimationType.Loop : AnimationType.Once, data.AnimationType);
                Assert.Equal(pictures.Sum(picture => picture.Steps) * step, data.GetDurationSeconds(), 0.0001);
                Animation2dPartData part = Assert.Single(data.Parts);
                List<Animation2dGuidKeyframeData> keys = Assert.Single(data.Tracks).SpriteKeyframes;
                Assert.Equal(pictures.Count + 1, keys.Count);
                Assert.Equal(keys[^2].Value, keys[^1].Value);

                // The engine's own player, over two loops: each picture is seen in the middle of its time.
                var player = new Animation2dCompositionSampler(Animation2dCompositionAdapter.Create(data));
                double before = 0;
                for (int i = 0; i < pictures.Count * (source.Loops ? 2 : 1); i++)
                {
                    FighterPicture picture = pictures[i % pictures.Count];
                    double half = picture.Steps * step / 2;
                    player.Update((float)(before + half));
                    before = half;
                    Assert.True(player.RuntimeState.TryGetPart(part.Id, out Animation2dPartRuntimeState shown));
                    Assert.Equal(Sprite(code, picture).Id, shown.SpriteId);
                    if (i < pictures.Count)
                        Assert.Equal(picture.Steps * step, keys[i + 1].TimeSeconds - keys[i].TimeSeconds, 0.0001);
                }

                // Longer than half of any last picture.
                player.Update(3);
                Assert.Equal(!source.Loops, player.IsFinished);
                Assert.True(player.RuntimeState.TryGetPart(part.Id, out Animation2dPartRuntimeState last));
                if (!source.Loops)
                    Assert.Equal(Sprite(code, pictures[^1]).Id, last.SpriteId);
            }
        }
    }

    [Fact]
    public void The_fighters_have_36_sheets_27_animations_of_5_views_and_one_shadow()
    {
        // One fighter has the two animations of a super attack scene, of five pictures.
        Assert.Equal((36 * 27 + 2) * 5, project.Files.Values.Count(file => file.StartsWith(FighterWriter.Directory) && file.EndsWith(".anim2d")));
        Assert.Equal(36 + 1, project.Files.Values.Count(file => file.StartsWith(FighterWriter.Directory) && file.EndsWith(".texture")));
        // The three poses of the ki blasts have one picture for each view.
        Assert.Equal(7924 + 36 * 3 * 5 + 5 * 5 + 1, project.Files.Values.Count(file => file.StartsWith(FighterWriter.Directory) && file.EndsWith(".sprite")));
    }
}
