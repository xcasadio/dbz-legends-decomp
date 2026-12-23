using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.UI;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsConverter;
using MGUI.Core.UI;
using MGUI.Shared.Input.Semantic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>
/// Converts the options screen, then loads and plays it with the engine's DataDrivenScreen on a headless desktop, against
/// the sprite positions of the port of the game (DbzLegendsRemaster/SELECT_EXE/OptionsScreen.cs).
/// </summary>
public sealed class OptionsScreenUiWriterTests : IDisposable
{
    private const double GameFrame = 1 / TitleExeConstants.NtscNonInterlacedRefreshHz;
    private static readonly string[] FrontElements = { "title", "rowMusic", "rowDifficulty", "rowButtons", "rowSaveLoad" };

    // The y of the title and of the labels once in place, and the x of the values, from the centre of the screen.
    private static readonly int[] FinalY = { -88, -48, -16, 16, 48 };
    private static readonly Dictionary<string, int> FinalX = new()
    {
        ["stereoValue"] = -40, ["monoValue"] = 52, ["normalValue"] = -40, ["superValue"] = 28, ["potaraValue"] = 88,
        ["player1Value"] = -40, ["player2Value"] = 20, ["saveValue"] = -40, ["loadValue"] = 20,
        ["stereoChoice"] = -32, ["normalChoice"] = -40, ["player1Choice"] = -32, ["saveChoice"] = -40,
    };

    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-options-ui-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly ScreenHost _host;
    private DataDrivenScreen _screen;
    private MGWindow _window;

    public OptionsScreenUiWriterTests()
    {
        string data = Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!;
        ConverterInputs inputs = ConverterInputs.Open(data);
        ProjectWriter.Write(_output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            OptionsScreenSource.Read(inputs.UsagiBPath, SelectExeConstants.Read(inputs.SelectExePath)),
            BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath), ModeSelectSourceTests.Read());
        _host = new ScreenHost(_output, Path.Combine(_output, "player"));
        (_screen, _window) = Open();
    }

    public void Dispose()
    {
        _host.Dispose();
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    private JObject Json(string relativePath) => _host.Json(relativePath);

    private (DataDrivenScreen Screen, MGWindow Window) Open()
    {
        DataDrivenScreen screen = _host.Open(OptionsScreenUiWriter.ScreenName);
        Assert.False(_host.IsVeilBlack, "The black veil of the title screen hides the options screen.");
        return (screen, _host.Window(screen));
    }

    private void Step(double seconds, params Keys[] keys) => _host.Step(seconds, keys);

    private void Press(Keys key)
    {
        Step(0.01, key);
        Step(0.01);
    }

    private void FinishEntrance()
    {
        for (int i = 0; i < 40; i++)
            Step(GameFrame);
        Assert.False(_screen.IsCommandSuspended);
    }

    private MGElement Element(string name) => _window.GetElementByName(name);

    private float X(string value) => FinalX[value] + Element("values").RenderTransform.Translation.X;

    private string FocusedRow => OptionsScreenUiWriter.Rows.Select(row => row.Element)
        .Single(row => Element(OptionsScreenUiWriter.MarkerElement(row)).Visibility == Visibility.Visible);

    private void AssertFront(Func<int, double> y, double scale, string when)
    {
        for (int i = 0; i < FrontElements.Length; i++)
        {
            UIRenderTransformValues(FrontElements[i], out Vector2 translation, out float scaleX);
            Assert.True(Math.Abs(FinalY[i] + translation.Y - y(i)) < 0.1, $"{FrontElements[i]} {when}: {FinalY[i] + translation.Y}, not {y(i)}");
            Assert.Equal(scale, scaleX, 3);
        }
    }

    private void UIRenderTransformValues(string name, out Vector2 translation, out float scaleX)
    {
        translation = Element(name).RenderTransform.Translation;
        scaleX = Element(name).RenderTransform.Scale.X;
    }

    [Fact]
    public void The_entrance_is_that_of_the_game_image_by_image()
    {
        double[] steps = { 22.4, 17.6, 14.4, 11.2, 8 };
        Step(0.00002); // Past the exact limits between two images.
        for (int frame = 1; frame <= 32; frame++)
        {
            Step(GameFrame);

            // BuildOptionsScreen: n = 0..10, y = 120 - n * step + pivot; then 21 steps of 8 pixels.
            int n = Math.Min(frame - 1, 10);
            AssertFront(i => 120 - n * steps[i] + (i == 0 ? 16 : 8), (n * 0x29 + 0xe66) / 4096.0, $"at image {frame}");
            foreach (string value in FinalX.Keys)
            {
                int x = FinalX[value] - 168 + 8 * Math.Max(0, frame - 11);
                Assert.Equal(x, X(value), 0.1);
                if (frame != 11) // The game hides them all until the first step of the slide.
                    Assert.True(Element(value).Opacity == (frame > 11 && x > -0x81 ? 1 : 0), $"{value} at image {frame}, x {x}");
            }

            Assert.Equal(frame / 32.0, Element("background").Opacity, 0.001);
        }
    }

    [Fact]
    public void The_exit_is_that_of_the_game_image_by_image()
    {
        FinishEntrance();
        Step(0.0001, Keys.Escape);
        Assert.True(_screen.IsCommandSuspended);

        double[] steps = { 22.4, 8, 11.2, 1.44, 1.76 };
        for (int frame = 1; frame <= 32; frame++)
        {
            Step(GameFrame);

            // UnwindOptionsScreen: 23 steps of 8 pixels, then n = 9..1.
            int n = 33 - frame;
            if (frame < 23)
                AssertFront(i => FinalY[i], 1, $"at image {frame}");
            else if (frame > 23)
                AssertFront(i => i == 0 ? 136 - n * steps[i] : n * steps[i] - 128, (n * 0x29 + 0xe66) / 4096.0, $"at image {frame}");

            foreach (string value in FinalX.Keys)
            {
                int x = FinalX[value] - 8 * Math.Min(frame, 23);
                Assert.Equal(x, X(value), 0.1);
                if (frame != 23) // The values still on the screen go with the first step of the labels.
                    Assert.True(Element(value).Opacity == (frame < 24 && x >= -0x7f ? 1 : 0), $"{value} at image {frame}, x {x}");
            }
        }

        Step(GameFrame);
        Step(GameFrame);
        Assert.Equal(new[] { "open:ModeSelectReturn", "close" }, _host.Calls);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_entrance_and_the_exit_last_the_same_time_at_every_frame_rate(int framesPerSecond)
    {
        double step = 1.0 / framesPerSecond;
        double Wait()
        {
            TimeSpan start = _host.Time;
            while (_screen.IsCommandSuspended)
                Step(step);
            return (_host.Time - start).TotalSeconds;
        }

        // 32 images of the game; the end is seen at the next image, and the wait takes one.
        Assert.InRange(Wait(), 32 * GameFrame - 0.001, 32 * GameFrame + 2 * step);
        Step(step);
        Step(step);
        Step(step, Keys.Escape);
        Assert.InRange(Wait(), 32 * GameFrame - 0.001, 32 * GameFrame + 2 * step);
    }

    [Fact]
    public void Up_and_down_change_the_row_in_a_loop_and_light_only_its_label()
    {
        FinishEntrance();
        Assert.Equal("rowMusic", FocusedRow);

        var seen = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            Press(Keys.Down);
            seen.Add(FocusedRow);
        }

        Assert.Equal(new[] { "rowDifficulty", "rowButtons", "rowSaveLoad", "rowMusic" }, seen);
        Press(Keys.Up);
        Assert.Equal("rowSaveLoad", FocusedRow);
        Assert.Empty(_host.Calls);
    }

    // 13 images, then every 5: docs/OPTIONS_AND_SAVE_STUDY.md, 1.4.
    [Fact]
    public void A_held_direction_repeats_as_in_the_game()
    {
        FinishEntrance();
        var changes = new List<double>();
        string row = FocusedRow;
        double start = _host.Time.TotalSeconds;
        for (int i = 0; i < 400; i++)
        {
            Step(0.001, Keys.Down);
            if (FocusedRow != row)
                changes.Add(_host.Time.TotalSeconds - start);
            row = FocusedRow;
        }

        Assert.Equal(4, changes.Count);
        Assert.Equal(0, changes[0], 0.004);
        Assert.Equal(13 * GameFrame, changes[1], 0.004);
        Assert.Equal(18 * GameFrame, changes[2], 0.004);
        Assert.Equal(23 * GameFrame, changes[3], 0.004);
    }

    [Fact]
    public void Nothing_acts_during_the_entrance()
    {
        for (int i = 0; i < 12; i++)
        {
            Step(GameFrame, Keys.Escape);
            Step(GameFrame, Keys.Down);
        }

        FinishEntrance();
        Assert.Empty(_host.Calls);
        Assert.Equal("rowMusic", FocusedRow);
    }

    [Fact]
    public void Every_image_stands_where_the_game_draws_it()
    {
        FinishEntrance();

        Assert.Equal(new Rectangle(0, 0, 320, 240), Element("background").LayoutBounds);
        Assert.Equal(new Rectangle(32, 16, 136, 32), Element("title").LayoutBounds);
        for (int row = 1; row < FrontElements.Length; row++)
        {
            var place = new Rectangle(32, 120 + FinalY[row] - 8, 80, 16);
            Assert.Equal(place, Element(FrontElements[row]).LayoutBounds);
            Assert.All(Element(FrontElements[row]).TraverseVisualTree<MGImage>(), image => Assert.Equal(place, image.LayoutBounds));
        }

        // Read in the emulator with the options screen at rest: band at (-120,-120), logo with its pivot (159,39) at (159,111).
        Assert.Equal(new Rectangle(40, 0, 59, 240), Placed("menu-band"));
        Assert.Equal(new Rectangle(160, 192, 159, 39), Placed("menu-logo"));

        foreach ((string value, int x) in FinalX)
            Assert.Equal(160 + x, Element(value).LayoutBounds.X);
    }

    private Rectangle Placed(string sprite)
        => Assert.Single(_window.TraverseVisualTree<MGImage>(), image => image.SourceName == sprite).LayoutBounds;

    // The values whose text is shown, one a row.
    private string[] Chosen => OptionsScreenUiWriter.Rows.SelectMany(row => row.Values)
        .Where(value => Element(OptionsScreenUiWriter.ChoiceElement(value)).Visibility == Visibility.Visible).ToArray();

    [Fact]
    public void The_chosen_values_are_the_defaults_of_the_game()
    {
        Assert.Equal(new[] { "stereo", "normal", "player1", "save" }, Chosen);
    }

    [Fact]
    public void Left_and_right_change_the_value_of_the_row_in_a_loop_and_at_once()
    {
        FinishEntrance();
        Press(Keys.Down);
        Assert.Equal("rowDifficulty", FocusedRow);

        var seen = new List<string>();
        foreach (Keys key in new[] { Keys.Right, Keys.Right, Keys.Right, Keys.Left })
        {
            Press(key);
            Assert.Equal(_host.Settings.GetValue("game.difficulty"), Chosen[1]);
            seen.Add(Chosen[1]);
        }

        Assert.Equal(new[] { "super", "potara", "normal", "potara" }, seen);
        Assert.Equal("rowDifficulty", FocusedRow);

        Press(Keys.Up);
        Press(Keys.Right);
        Assert.Equal("mono", _host.Settings.GetValue("audio.output"));
        Assert.Equal(new[] { "mono", "potara", "player1", "save" }, Chosen);
        Assert.False(File.Exists(_host.SettingsFile));
        Assert.Empty(_host.Calls);
    }

    [Fact]
    public void The_second_player_needs_the_second_gamepad()
    {
        FinishEntrance();
        Press(Keys.Down);
        Press(Keys.Down);
        Press(Keys.Right);
        Assert.Equal("player1", Chosen[2]);

        _host.GamePads.Add(2);
        Press(Keys.Right);
        Assert.Equal("player2", Chosen[2]);
    }

    [Fact]
    public void Leaving_keeps_the_values_the_row_and_the_choices_and_writes_nothing()
    {
        FinishEntrance();
        Press(Keys.Down);
        Press(Keys.Right);
        Press(Keys.Down);
        Press(Keys.Down);
        Press(Keys.Right);
        Press(Keys.Escape);
        for (int i = 0; i < 40; i++)
            Step(GameFrame);
        Assert.Equal(new[] { "open:ModeSelectReturn", "close" }, _host.Calls);
        Assert.False(File.Exists(_host.SettingsFile));

        (_screen, _window) = Open();
        FinishEntrance();
        Assert.Equal("rowSaveLoad", FocusedRow);
        Assert.Equal(new[] { "stereo", "super", "player1", "load" }, Chosen);
    }

    [Fact]
    public void Every_image_names_one_catalogued_sprite()
    {
        ILookup<string, string> catalog = Json("AssetInfos.json")["asset_infos"]!
            .ToLookup(info => (string)info["name"]!, info => (string)info["file_name"]!);
        List<MGImage> images = _window.TraverseVisualTree<MGImage>().ToList();

        // The background, the band, the logo, the title, two images a label, a box and a text a value, and the two messages.
        Assert.Equal(4 + 4 * 2 + 9 * 2 + 2, images.Count);
        Assert.All(images, image => Assert.EndsWith(".sprite", Assert.Single(catalog[image.SourceName])));
    }

    [Fact]
    public void Circle_confirms_and_cross_cancels()
    {
        var mapping = new ButtonsMapping();
        mapping.Load(Json(TitleScreenUiWriter.InputMappingName + ".buttonsMapping"));

        Assert.Equal(Buttons.B, mapping.Buttons.Single(entry => entry.Name == nameof(InputAction.Submit)).KeyButton.GamePadButton);
        Assert.Equal(Buttons.A, mapping.Buttons.Single(entry => entry.Name == nameof(InputAction.Cancel)).KeyButton.GamePadButton);
        Assert.Equal((217, 84), (mapping.RepeatInitialDelayMs, mapping.RepeatIntervalMs));
    }
}
