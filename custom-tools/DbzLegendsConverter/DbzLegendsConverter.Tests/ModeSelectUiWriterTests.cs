using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.UI;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsConverter;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>
/// Converts the mode select menu, then loads and plays it with the engine's DataDrivenScreen on a headless desktop, against
/// the positions of the game (docs/MODE_SELECT_STUDY.md, 4 and 8).
/// </summary>
public sealed class ModeSelectUiWriterTests : IDisposable
{
    private const double GameFrame = 1 / TitleExeConstants.NtscNonInterlacedRefreshHz;
    private const int EntranceFrames = 108;
    private const int FlashStart = 100;

    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-mode-ui-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly ModeSelectSource _source = ModeSelectSourceTests.Read();
    private readonly ScreenHost _host;
    private DataDrivenScreen _screen;
    private MGWindow _window;
    private readonly double _start;

    public ModeSelectUiWriterTests()
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!);
        ProjectWriter.Write(_output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            _source.Options, BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath), _source);
        _host = new ScreenHost(_output, Path.Combine(_output, "player"));
        _screen = _host.Open(ModeSelectUiWriter.ScreenName);
        _window = _host.Window(_screen);

        // The world has just come after half a minute on the title: the entrance starts once the fade is over.
        _host.StepFirstFrameOfWorld(30);
        Assert.Equal(-240, Offset(ModeSelectUiWriter.WallDownElement).Y);
        Step(GameFrame + 0.00001);
        _start = _host.Time.TotalSeconds;
    }

    public void Dispose()
    {
        _host.Dispose();
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    private void Step(double seconds, params Keys[] keys) => _host.Step(seconds, keys);

    private void Press(Keys key)
    {
        Step(0.01, key);
        Step(0.01);
    }

    private void FinishEntrance()
    {
        for (int i = 0; i <= EntranceFrames; i++)
            Step(GameFrame);
        Assert.False(_screen.IsCommandSuspended);
    }

    private MGElement Element(string name) => _window.GetElementByName(name);

    private Vector2 Offset(string name) => Element(name).RenderTransform.Translation;

    // Shown on the screen: the element and what holds it.
    private bool IsShown(string name)
    {
        for (MGElement? element = Element(name); element != null; element = element.Parent)
        {
            if (element.Opacity == 0 || element.Visibility != Visibility.Visible)
                return false;
        }

        return true;
    }

    private string LitRow => Assert.Single(ModeSelectSource.Rows, row => IsShown(ModeSelectUiWriter.LightElement(row)));

    private string Portrait => Assert.Single(ModeSelectSource.Rows, row => IsShown(ModeSelectUiWriter.PortraitElement(row)));

    // Four images, a long step then three short ones, from image 32 on.
    private static double Grouped(int start, int longStep, int step, int end, int image)
    {
        int moved = Math.Max(0, image - 31);
        int groups = moved / 4;
        int rest = moved % 4;
        int distance = groups * (longStep + 3 * step) + (rest > 0 ? longStep + (rest - 1) * step : 0);
        return longStep > 0 ? Math.Min(start + distance, end) : Math.Max(start + distance, end);
    }

    private void At(double image)
    {
        double seconds = _start + image * GameFrame + 0.00002 - _host.Time.TotalSeconds; // Past the exact limit between two images.
        Step(seconds);
    }

    // The game goes by four uneven steps, and this evenly: no further apart than half of a long step, and its last long step.
    [Fact]
    public void The_entrance_brings_the_title_the_rows_and_the_panel_with_the_game()
    {
        for (int image = 1; image < EntranceFrames; image++)
        {
            At(image);
            Assert.Equal(Grouped(-336, 12, 4, -84, image), -84 + Offset(ModeSelectUiWriter.TitleElement).X, 6.5);
            Assert.Equal(Grouped(160, -16, -4, -136, image), -136 + Offset(ModeSelectUiWriter.RowsElement).X, 9.0);
            Assert.Equal(Grouped(-216, 8, 4, -48, image), -48 + Offset(ModeSelectUiWriter.PanelElement).Y, 4.0);
            if (image is <= 31 or >= 72)
            {
                Assert.Equal(image <= 31 ? -252 : 0, Offset(ModeSelectUiWriter.TitleElement).X, 0.01);
                Assert.Equal(image <= 31 ? 296 : 0, Offset(ModeSelectUiWriter.RowsElement).X, 0.01);
            }

            if (image > 2) // The focus comes on the first frames, while the panel is out of the screen.
                Assert.Equal("campaign", Portrait);
            Assert.All(ModeSelectSource.Rows, row => Assert.False(IsShown(ModeSelectUiWriter.LightElement(row))));
        }
    }

    [Fact]
    public void The_bands_fall_and_rise_then_slide_under_the_one_that_stays()
    {
        for (int image = 1; image < EntranceFrames; image++)
        {
            At(image);
            bool isWall = image < 31;
            Assert.Equal(isWall, IsShown(ModeSelectUiWriter.WallDownElement));
            Assert.Equal(isWall, IsShown(ModeSelectUiWriter.WallUpElement));
            Assert.Equal(!isWall && image < FlashStart, IsShown(ModeSelectUiWriter.WallLeftElement));
            Assert.Equal(!isWall && image < FlashStart, IsShown(ModeSelectUiWriter.WallRightElement));
            Assert.Equal(!isWall, IsShown(ModeSelectUiWriter.BandElement));
            if (isWall)
            {
                Assert.Equal(-240 + 8 * image, Offset(ModeSelectUiWriter.WallDownElement).Y, 0.1);
                Assert.Equal(240 - 8 * image, Offset(ModeSelectUiWriter.WallUpElement).Y, 0.1);
            }
            else if (image < 99)
            {
                // 15, 30, 45, 59 pixels in the game; a band at 0 and one at 59 are the same picture.
                float slide = 59 * ((image - 31) % 4) / 4f;
                Assert.Equal(slide, Offset(ModeSelectUiWriter.WallLeftElement).X, 0.1);
                Assert.Equal(-slide, Offset(ModeSelectUiWriter.WallRightElement).X, 0.1);
            }
        }

        // The bands of the slide start next to the one that stays, on its two sides.
        Assert.Equal(new[] { -78, -19 }, Lefts(ModeSelectUiWriter.WallLeftElement));
        Assert.Equal(new[] { 99, 158, 217, 276, 335 }, Lefts(ModeSelectUiWriter.WallRightElement));
        Assert.Equal(new[] { -19, 99, 217 }, Lefts(ModeSelectUiWriter.WallDownElement));
        Assert.Equal(new[] { 40, 158, 276 }, Lefts(ModeSelectUiWriter.WallUpElement));
    }

    [Fact]
    public void The_bands_cover_the_screen_while_they_slide()
    {
        string[] layers = { ModeSelectUiWriter.WallLeftElement, ModeSelectUiWriter.BandElement, ModeSelectUiWriter.WallRightElement };
        for (double image = 31; image < 99; image += 0.5)
        {
            At(image);
            int covered = 0;
            foreach ((float left, float right) in layers.SelectMany(layer => Element(layer).TraverseVisualTree<MGImage>()).Select(Drawn).Order())
            {
                if (left <= covered)
                    covered = Math.Max(covered, (int)MathF.Ceiling(right));
            }

            Assert.True(covered >= 320, $"image {image}: nothing at x = {covered}");
        }
    }

    // What is left of an image once it is moved and cut by what holds it, from left to right. The layers here only move.
    private static (float Left, float Right) Drawn(MGImage image)
    {
        (float left, float right) = (image.LayoutBounds.Left, image.LayoutBounds.Right);
        for (MGElement? element = image; element != null; element = element.Parent)
        {
            if (element.ClipToBounds)
                (left, right) = (Math.Max(left, element.LayoutBounds.Left), Math.Min(right, element.LayoutBounds.Right));
            if (element is not MGWindow)
                (left, right) = (left + element.RenderTransform.Translation.X, right + element.RenderTransform.Translation.X);
        }

        return (left, right);
    }

    private int[] Lefts(string layer)
        => Element(layer).TraverseVisualTree<MGImage>().Select(image => image.LayoutBounds.X).Order().ToArray();

    [Fact]
    public void The_logo_shrinks_with_its_copies_behind_it()
    {
        // Read in the emulator: the place of the point (159, 39), then the scale over 0x1000.
        var game = new Dictionary<int, (int X, int Scale)>
        {
            [75] = (-17, 0x3a3c), [79] = (23, 0x332f), [83] = (63, 0x2c22), [87] = (103, 0x2515), [91] = (143, 0x1e08),
            [92] = (159, 0x1cbf), [96] = (159, 0x15b2), [99] = (159, 0xfee),
        };
        for (int image = 1; image < 108; image++)
        {
            At(image);
            Assert.Equal(image >= 73, IsShown(ModeSelectUiWriter.LogoElement));
            for (int copy = 0; copy <= 10; copy++)
            {
                string name = copy == 0 ? ModeSelectUiWriter.LogoElement : ModeSelectUiWriter.LogoCopyElement(copy);
                Assert.Equal(image >= Math.Max(73, 72 + copy) && (copy == 0 || image < FlashStart), IsShown(name));
                if ((copy == 0 || image < FlashStart) && image - copy >= 72 && game.TryGetValue(image - copy, out (int X, int Scale) expected))
                {
                    Assert.Equal(expected.X, 159 + Offset(name).X, 8.0);
                    Assert.Equal(Offset(name).X, Offset(name).Y);
                    Assert.Equal(expected.Scale / 4078.0, Element(name).RenderTransform.Scale.X, 0.05);
                }
            }
        }

        FinishEntrance();
        Assert.Equal((Vector2.Zero, Vector2.One), (Offset(ModeSelectUiWriter.LogoElement), Element(ModeSelectUiWriter.LogoElement).RenderTransform.Scale));
        Assert.False(IsShown(ModeSelectUiWriter.LogoCopyElement(10)));
    }

    [Fact]
    public void The_copies_come_on_their_image_and_go_under_the_flash()
    {
        var first = new Dictionary<string, int>
        {
            [ModeSelectUiWriter.TitleCopyElement(0)] = 68, [ModeSelectUiWriter.TitleCopyElement(2)] = 60,
            [ModeSelectUiWriter.PlateElement(0, 0)] = 68, [ModeSelectUiWriter.PlateElement(2, 1)] = 60, [ModeSelectUiWriter.PlateElement(1, 2)] = 52,
            [ModeSelectUiWriter.PanelCopyElement(0)] = 60, [ModeSelectUiWriter.PanelCopyElement(2)] = 52,
        };
        for (int image = 1; image <= EntranceFrames; image++)
        {
            At(image);
            Assert.All(first, copy => Assert.Equal(image >= copy.Value && image < FlashStart, IsShown(copy.Key)));
        }

        Assert.False(IsShown(ModeSelectUiWriter.WallsElement));
    }

    [Fact]
    public void The_flash_is_a_white_that_fades_out_evenly_over_the_menu_at_rest()
    {
        At(FlashStart - 1);
        MGElement flash = Element(ModeSelectUiWriter.FlashElement);
        Assert.Equal(0, flash.Opacity);
        Assert.Equal(new Rectangle(0, 0, 320, 240), flash.LayoutBounds);
        Assert.Matches("<OverlayPanel (?=[^>]*Name=\"flash\")(?=[^>]*Background=\"White\")", Xaml());

        // The game: 4/4, 3/4, 2/4, 1/4, two images each. Between two of its steps too, the light goes down.
        float last = 1.01f;
        for (double image = FlashStart; image < EntranceFrames; image += 0.25)
        {
            At(image);
            Assert.Equal((EntranceFrames - image) / 8, flash.Opacity, 0.001);
            Assert.True(flash.Opacity < last);
            last = flash.Opacity;
            Assert.Equal((Vector2.Zero, Vector2.One), (Offset(ModeSelectUiWriter.LogoElement), Element(ModeSelectUiWriter.LogoElement).RenderTransform.Scale));
        }

        FinishEntrance();
        Assert.Equal(0, flash.Opacity);
    }

    private string Xaml() => File.ReadAllText(Path.Combine(_output, Path.ChangeExtension(ModeSelectUiWriter.ScreenRelativePath, ".xaml")));

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_entrance_lasts_the_same_time_at_every_rate(int rate)
    {
        int images = 0;
        while (_screen.IsCommandSuspended && images < 10 * rate)
        {
            Step(1.0 / rate);
            images++;
        }

        Assert.InRange(images / (double)rate, EntranceFrames * GameFrame, EntranceFrames * GameFrame + 1.0 / rate + 0.001);
    }

    [Fact]
    public void Nothing_answers_during_the_entrance()
    {
        while (_host.Time.TotalSeconds < _start + (EntranceFrames - 4) * GameFrame)
        {
            Press(Keys.Down);
            Press(Keys.Enter);
            Press(Keys.Escape);
        }

        Assert.True(_screen.IsCommandSuspended);
        FinishEntrance();
        Assert.Equal(("campaign", "campaign"), (LitRow, Portrait));
        Assert.Empty(_host.Calls);
        Assert.Same(_screen, _host.Top);
    }

    [Fact]
    public void Up_and_down_go_around_the_rows_with_their_portrait()
    {
        FinishEntrance();
        Assert.Equal(("campaign", "campaign"), (LitRow, Portrait));
        foreach (string row in new[] { "versus", "options", "campaign" })
        {
            Press(Keys.Down);
            Assert.Equal((row, row), (LitRow, Portrait));
        }

        foreach (string row in new[] { "options", "versus", "campaign" })
        {
            Press(Keys.Up);
            Assert.Equal((row, row), (LitRow, Portrait));
        }

        Press(Keys.Left);
        Press(Keys.Right);
        Assert.Equal("campaign", LitRow);
    }

    [Theory]
    [InlineData("campaign", Keys.Enter)]
    [InlineData("campaign", Keys.Escape)]
    [InlineData("versus", Keys.Enter)]
    [InlineData("versus", Keys.Escape)]
    [InlineData("options", Keys.Escape)]
    public void A_row_with_no_screen_and_cancel_do_nothing(string row, Keys key)
    {
        FinishEntrance();
        Choose(row);
        Press(key);
        Step(1);

        Assert.Empty(_host.Calls);
        Assert.Same(_screen, _host.Top);
        Assert.False(_screen.IsCommandSuspended);
        Press(Keys.Down);
        Assert.NotEqual(row, LitRow);
    }

    // As in the options screen: 0.217 s, then every 0.084 s.
    [Fact]
    public void A_held_direction_repeats()
    {
        FinishEntrance();
        Step(0.01, Keys.Down);
        Assert.Equal("versus", LitRow);
        Step(0.2, Keys.Down);
        Assert.Equal("versus", LitRow);
        Step(0.03, Keys.Down);
        Assert.Equal("options", LitRow);
        Step(0.09, Keys.Down);
        Assert.Equal("campaign", LitRow);
    }

    // The input Start leaves the title screen; here nothing listens to it.
    [Theory]
    [InlineData(ModeSelectUiWriter.ScreenName)]
    [InlineData(ModeSelectUiWriter.ReturnScreenName)]
    public void No_input_runs_a_command_by_itself(string name)
    {
        string file = name == ModeSelectUiWriter.ScreenName ? ModeSelectUiWriter.ScreenRelativePath : ModeSelectUiWriter.ReturnScreenRelativePath;
        var asset = new UIScreenAsset();
        asset.Load(_host.Json(file));
        Assert.Empty(asset.InputCommands);
    }

    private void Choose(string row)
    {
        for (int i = 0; i < ModeSelectSource.Rows.Count && LitRow != row; i++)
            Press(Keys.Down);
        Assert.Equal(row, LitRow);
    }

    private void StepUntil(Func<bool> isDone, double seconds)
    {
        for (int i = 0; i < 2000 && !isDone(); i++)
            Step(seconds);
        Assert.True(isDone());
    }

    private void OpenOptions()
    {
        FinishEntrance();
        Choose("options");
        Step(0.0001, Keys.Enter);
        Assert.True(_screen.IsCommandSuspended);
    }

    // The top screen, once its entrance is over.
    private void Finish(string screenName)
    {
        Step(40 * GameFrame);
        Step(0.01);
        Assert.Equal(screenName, _host.TopName);
        Assert.False(_host.Top.IsCommandSuspended);
        _screen = _host.Top;
        _window = _host.Window(_screen);
    }

    // BuildOptionsScreen moves the menu away in 32 images: the title by 4 pixels up, the rows by 8 to the left, the panel by 4 to the right.
    [Fact]
    public void The_menu_makes_way_for_the_options_screen()
    {
        OpenOptions();
        for (int image = 1; image < 32; image++)
        {
            Step(GameFrame);
            Assert.Equal(-4 * image, Offset(ModeSelectUiWriter.TitleElement).Y, 0.1);
            Assert.Equal(-8 * image, Offset(ModeSelectUiWriter.RowsElement).X, 0.1);
            Assert.Equal(4 * image, Offset(ModeSelectUiWriter.PanelElement).X, 0.1);
            Assert.Equal(1 - image / 32.0, Element(ModeSelectUiWriter.BallsElement).Opacity, 0.001);
            Assert.True(IsShown(ModeSelectUiWriter.BandElement) && IsShown(ModeSelectUiWriter.LogoElement));
            Assert.Equal(("options", "options"), (LitRow, Portrait));
        }

        Assert.Empty(_host.Calls);
        Step(GameFrame);
        Step(0.001);
        Assert.Equal(new[] { "open:Options", "close" }, _host.Calls);
        Finish(OptionsScreenUiWriter.ScreenName);
    }

    [Fact]
    public void The_menu_comes_back_from_the_options_screen_on_their_row()
    {
        OpenOptions();
        Step(33 * GameFrame);
        Finish(OptionsScreenUiWriter.ScreenName);
        Step(0.0001, Keys.Escape);
        StepUntil(() => _host.TopName != OptionsScreenUiWriter.ScreenName, 0.001);

        _screen = _host.Top;
        _window = _host.Window(_screen);
        double start = _host.Time.TotalSeconds;
        for (int image = 1; image < 32; image++)
        {
            Step(start + image * GameFrame - _host.Time.TotalSeconds);
            Assert.Equal(-128 + 4 * image, Offset(ModeSelectUiWriter.TitleElement).Y, 0.1);
            Assert.Equal(-256 + 8 * image, Offset(ModeSelectUiWriter.RowsElement).X, 0.1);
            Assert.Equal(128 - 4 * image, Offset(ModeSelectUiWriter.PanelElement).X, 0.1);
            Assert.True(IsShown(ModeSelectUiWriter.BandElement) && IsShown(ModeSelectUiWriter.LogoElement));
            if (image > 2) // The focus comes on the first frames, while the rows and the panel are out of the screen.
                Assert.Equal(("options", "options"), (LitRow, Portrait));
            Assert.True(_screen.IsCommandSuspended);
        }

        Finish(ModeSelectUiWriter.ReturnScreenName);
        Assert.Equal(("options", "options"), (LitRow, Portrait));
        Vector2 ball = Offset(ModeSelectUiWriter.BallElement(1));
        Step(1);
        Assert.NotEqual(ball, Offset(ModeSelectUiWriter.BallElement(1)));
        Press(Keys.Down);
        Assert.Equal(("campaign", "campaign"), (LitRow, Portrait));
    }

    [Fact]
    public void Going_and_coming_back_twice_leaves_one_screen_that_answers()
    {
        OpenOptions();
        for (int i = 0; i < 2; i++)
        {
            Step(33 * GameFrame);
            Finish(OptionsScreenUiWriter.ScreenName);
            Press(Keys.Escape);
            Step(33 * GameFrame);
            Finish(ModeSelectUiWriter.ReturnScreenName);
            Assert.Single(_host.Desktop.Windows);
            if (i == 0)
                Press(Keys.Enter);
        }

        Assert.Equal(new[] { "open:Options", "close", "open:ModeSelectReturn", "close", "open:Options", "close", "open:ModeSelectReturn", "close" }, _host.Calls);
        Press(Keys.Up);
        Assert.Equal("versus", LitRow);
    }

    [Fact]
    public void The_images_stand_where_the_game_draws_them()
    {
        FinishEntrance();
        void At(string name, int x, int y, int width, int height)
        {
            Assert.True(IsShown(name), name);
            Assert.Equal(new Rectangle(x, y, width, height), Element(name).LayoutBounds);
        }

        Assert.Equal(new[] { 40 }, Lefts(ModeSelectUiWriter.BandElement));
        At(ModeSelectUiWriter.LogoElement, 160, 192, 159, 39);
        At(ModeSelectUiWriter.RowElement("campaign"), 24, 72, 144, 24);
        At(ModeSelectUiWriter.RowElement("versus"), 24, 104, 144, 24);
        At(ModeSelectUiWriter.RowElement("options"), 24, 136, 144, 24);
        At(ModeSelectUiWriter.PortraitElement("campaign"), 224, 96, 80, 48);
        Assert.Equal(new Rectangle(76, 12, 176, 40), Element(ModeSelectUiWriter.TitleElement).TraverseVisualTree<MGImage>().Single().LayoutBounds);
        foreach (string name in new[] { ModeSelectUiWriter.TitleElement, ModeSelectUiWriter.RowsElement, ModeSelectUiWriter.PanelElement })
            Assert.Equal(Vector2.Zero, Offset(name));

        // From back to front.
        Assert.Equal(
            new[] { "balls", "walls", "band", "copies", "panel", "rows", "title", "logoLayer", "logoCopies", "flash" },
            Element(ModeSelectUiWriter.BallsElement).Parent.GetChildren().Select(layer => layer.Name));
    }

    // RunModeMenu: x = -sin * R / 4096 * 1.2 and y = cos * R / 4096 * 0.8, cut to whole pixels; the axes swap at R = 0.
    [Fact]
    public void The_balls_follow_the_path_of_the_game()
    {
        Step(_start + EntranceFrames * GameFrame - _host.Time.TotalSeconds);
        StepUntil(() => !_screen.IsCommandSuspended, 0.0001);

        ModeSelectConstants constants = _source.Constants;
        int radius = 250;
        bool isTall = false;
        int shown = 0;
        for (int image = 0; image < 2 * 1146; image++)
        {
            int cycleImage = image % 1146;
            if (cycleImage == 0)
                (radius, isTall) = (250, false);
            for (int ball = 0; ball < 7; ball++)
            {
                int angle = (50 * ball + 2 * cycleImage) % 360;
                int x = (int)(-constants.Sine(angle) * radius / 4096.0 * (isTall ? 0.8 : 1.2));
                int y = (int)(constants.Cosine(angle) * radius / 4096.0 * (isTall ? 1.2 : 0.8));
                Vector2 place = Offset(ModeSelectUiWriter.BallElement(ball + 1));
                bool isOut = IsOut(x, y);
                if (!isOut || !IsOut(place.X, place.Y))
                {
                    shown++;
                    double tolerance = image < 1146 ? 1.6 : 13; // The loop starts again on the next frame: up to one image late.
                    Assert.True(Math.Abs(place.X - x) < tolerance && Math.Abs(place.Y - y) < tolerance, $"ball {ball + 1} at image {image}: {place}, not {x},{y}");
                }

                // One place to the next in the loop, and the jump of the radius, are out of the screen.
                if (cycleImage is 0 or 1145)
                    Assert.True(isOut, $"ball {ball + 1} at image {image}");
            }

            if (radius < (isTall ? -312 : -260))
                radius = isTall ? 312 : 260;
            if (radius == 0)
                isTall = !isTall;
            radius--;
            Step(GameFrame);
        }

        Assert.True(shown > 5000, $"{shown} places on the screen");
    }

    private static bool IsOut(double x, double y)
    {
        double outX = Math.Max(Math.Abs(x) - 160, 0);
        double outY = Math.Max(Math.Abs(y) - 120, 0);
        return outX * outX + outY * outY > 35.5 * 35.5;
    }

    // Nothing of the image of a ball is further from its centre than the radius that tells when it is out of the screen.
    [Fact]
    public void The_image_of_a_ball_is_round()
    {
        OptionsSprite ball = _source.Sprite("mode-ball");
        PsxTools.PsxImageDecoder.RgbaImage image = _source.Images.Single(candidate => candidate.Name == ball.ImageName).Pixels;
        for (int y = 0; y < ball.Source.Height; y++)
        {
            for (int x = 0; x < ball.Source.Width; x++)
            {
                if (image.Rgba[(y * image.Width + x) * 4 + 3] != 0)
                    Assert.True(Math.Sqrt(Math.Pow(x + 0.5 - 35, 2) + Math.Pow(y + 0.5 - 35, 2)) <= 35.5, $"{x},{y}");
            }
        }
    }

    [Fact]
    public void Every_image_is_catalogued()
    {
        ILookup<string, string> catalog = _host.Json("AssetInfos.json")["asset_infos"]!
            .ToLookup(info => (string)info["name"]!, info => (string)info["file_name"]!);
        List<MGImage> images = _window.TraverseVisualTree<MGImage>().ToList();

        // 7 balls and 28 stars, 13 bands, 3 + 9 + 3 copies, the panel and 3 portraits, 2 images a row, the title, 11 logos.
        Assert.Equal(35 + 13 + 1 + 15 + 4 + 6 + 1 + 11, images.Count);
        Assert.All(images, image => Assert.EndsWith(".sprite", Assert.Single(catalog[image.SourceName])));
        Assert.InRange(new FileInfo(Path.Combine(_output, ModeSelectUiWriter.ScreenRelativePath)).Length, 1, 400_000);
    }
}
