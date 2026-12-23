using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.UI;
using DbzLegendsConverter;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>
/// Plays the button screens over the options screen with the engine's code, against the places read in the emulator, image by
/// image (PCSX-Redux, 2026-12-23), and the rules of FUN_80028B38 @ 0x80028B38.
/// </summary>
public sealed class ButtonScreenUiWriterTests : IDisposable
{
    private const double GameFrame = 1 / TitleExeConstants.NtscNonInterlacedRefreshHz;
    private const string Player1 = "input.player1";
    private const string Player2 = "input.player2";

    // docs/OPTIONS_AND_SAVE_STUDY.md, 2.3.
    private static readonly Buttons[] Rows =
    {
        Buttons.DPadUp, Buttons.DPadDown, Buttons.B, Buttons.X, Buttons.Y, Buttons.A,
        Buttons.LeftShoulder, Buttons.LeftTrigger, Buttons.RightShoulder, Buttons.RightTrigger, Buttons.Back,
    };

    // Where the line of each row ends, on the button (the table of FUN_80028B38, from the centre of the screen).
    private static readonly Vector2[] LineEnds =
    {
        new(200, 140), new(200, 156), new(293, 150), new(262, 150), new(280, 140), new(278, 158),
        new(200, 115), new(200, 110), new(280, 115), new(280, 110), new(228, 156),
    };

    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-buttons-ui-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly ScreenHost _host;

    public ButtonScreenUiWriterTests()
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!);
        ProjectWriter.Write(_output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            OptionsScreenSource.Read(inputs.UsagiBPath, SelectExeConstants.Read(inputs.SelectExePath)),
            BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath));
        _host = new ScreenHost(_output, Path.Combine(_output, "player"));
        _host.Open(OptionsScreenUiWriter.ScreenName);
        Wait(40);
        Press(Keys.Down);
        Press(Keys.Down);
        Assert.Equal("rowButtons", FocusedName);
    }

    public void Dispose()
    {
        _host.Dispose();
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        Directory.Delete(_output, recursive: true);
    }

    private string? FocusedName => (_host.Desktop.FocusedKeyboardHandler as MGElement)?.Name;

    private MGElement Element(string name) => _host.Window(_host.Top).GetElementByName(name);

    private bool IsShown(string name) => Element(name).Visibility == Visibility.Visible;

    private string Image(Buttons button) => ((MGImage)Element(ButtonScreenUiWriter.ImageElement(button))).SourceName;

    private Buttons ButtonOf(string setting, string action) => _host.Settings.GetButton(setting, action);

    private void Wait(int frames)
    {
        for (int i = 0; i < frames; i++)
            _host.Step(GameFrame);
    }

    private void WaitTime(double frames)
    {
        Wait((int)frames);
        if (frames % 1 != 0)
            _host.Step(frames % 1 * GameFrame);
    }

    private void Press(Keys key)
    {
        _host.Step(GameFrame, key);
        _host.Step(GameFrame);
    }

    /// <summary>Confirms the row 操作設定, and stops at the image that opens the screen.</summary>
    private void Confirm(string expectedScreen)
    {
        _host.Step(0.00002, Keys.Enter);
        for (int i = 0; i < 5 && _host.TopName != expectedScreen; i++)
            _host.Step(0.00002);
        Assert.Equal(expectedScreen, _host.TopName);
    }

    private void OpenScreen(int player = 1)
    {
        Confirm($"ButtonConfig{player}P");
        Wait(45);
        Assert.False(_host.Top.IsCommandSuspended);
        Assert.Equal("rowDPadUp", FocusedName);
    }

    private void Select(Buttons button)
    {
        for (int i = 0; i < 12 && FocusedName != ButtonScreenUiWriter.RowElement(button); i++)
            Press(Keys.Down);
        Assert.Equal(ButtonScreenUiWriter.RowElement(button), FocusedName);
    }

    private void Exchange(Buttons first, Buttons second)
    {
        Select(first);
        Press(Keys.Enter);
        Select(second);
        Press(Keys.Enter);
        Wait(35);
        Assert.False(_host.Top.IsCommandSuspended);
    }

    // The y of a label and its horizontal scale, from the centre of the screen.
    private (float Y, float Scale) Place(string name, int start)
        => (start + Element(name).RenderTransform.Translation.Y, Element(name).RenderTransform.Scale.X * 4096);

    // Time after Circle, in images: the title, 音楽, 難易度, 操作設定, 設定, the first row, the last row, the scales of the title, of
    // the rows and of the gamepad, and its angle. The places of the title, of the labels and of the rows were read in the game,
    // which shows each 1.5 image later in the entrance and 0.5 image later in the exit: the order of its code, not a part of
    // the motion. The header, which starts with them, and the gamepad follow from the steps of the game.
    private static readonly double[][] Entrance =
    {
        new double[] { 5, -88, -48, -16, 16, 48, 0, 0, 4096, 0, 766, 55.4 },
        new double[] { 20, -88, -48, -16, 16, 48, 0, 0, 4096, 0, 2656, 221.5 },
        new double[] { 20.5, -79, -51, -20, 11.5, 40, 4, 11, 4080, 163, 2719, 227.1 },
        new double[] { 23.5, -25, -70, -47, -15.5, -1, -15, 32, 3984, 1146, 3097, 260.3 },
        new double[] { 28.5, 64, -102, -92, -60.5, -71, -49, 66, 3824, 2785, 3727, 315.7 },
        new double[] { 32.5, 136, -128, -128, -96, -128, -76, 94, 3696, 4096, 4096, 360 },
    };

    private static readonly double[][] Exit =
    {
        new double[] { 0.5, 127, -124, -123, -91.5, -120, -72, 90, 3712, 3932, 4033, 352 },
        new double[] { 5.5, 37, -92, -79, -46.5, -50, -39, 56, 3872, 2293, 3403, 272 },
        new double[] { 11.5, -70, -54, -25, 7.5, 33, 1, 14, 4064, 327, 2647, 176 },
        new double[] { 12.5, -88, -48, -16, 16, 48, 8, 8, 4096, 0, 2521, 160 },
        new double[] { 19.5, -88, -48, -16, 16, 48, 8, 8, 4096, 0, 1639, 104 },
        new double[] { 31.5, -88, -48, -16, 16, 48, 8, 8, 4096, 0, 127, 8 },
    };

    private void AssertPlaces(double[] game, string when)
    {
        void Near(double expected, double value, double tolerance, string what)
            => Assert.True(Math.Abs(expected - value) <= tolerance, $"{what}, {when} image {game[0]}: {value}, not {expected}");

        (string Name, int Start)[] labels = { ("title", -88), ("label-music", -48), ("label-difficulty", -16), ("header", 16), ("label-save-load", 48) };
        for (int i = 0; i < labels.Length; i++)
        {
            // The game truncates to a pixel.
            (float y, float scale) = Place(labels[i].Name, labels[i].Start);
            Near(game[1 + i], y, 1.1, labels[i].Name);
            Near(labels[i].Name == "header" ? 4096 : game[8], scale, 2, labels[i].Name + " scale");
        }

        float rows = Element("rows").RenderTransform.Scale.X;
        Near(game[9], rows * 4096, 2, "rows scale");
        if (game[9] > 0)
        {
            Near(game[6], 8 - 84 * rows, 1.1, "first row");
            Near(game[7], 8 + 86 * rows, 1.1, "last row");
        }

        Near(game[10], Element("gamepad").RenderTransform.Scale.X * 4096, 6, "gamepad scale");
        Near(game[11], Element("gamepad").RenderTransform.Rotation, 0.6, "gamepad angle");
    }

    [Fact]
    public void The_entrance_is_that_of_the_game()
    {
        Confirm("ButtonConfig1P");
        double time = 0;
        foreach (double[] game in Entrance)
        {
            WaitTime(game[0] - time);
            time = game[0];
            AssertPlaces(game, "entrance");
            Assert.Equal(Math.Min(1, time / 20), Element("background").Opacity, 0.01);
            if (time < 32.5)
                Assert.Equal((0f, 0f), (Element("player").Opacity, Element("lines").Opacity));
        }

        // The caption and the lines show as soon as everything is in place.
        _host.Step(GameFrame / 2);
        Assert.Equal((1f, 1f), (Element("player").Opacity, Element("lines").Opacity));
    }

    [Fact]
    public void The_exit_is_that_of_the_game_and_gives_the_options_back()
    {
        OpenScreen();
        _host.Step(0.00002, Keys.Escape);
        double time = 0;
        foreach (double[] game in Exit)
        {
            WaitTime(game[0] - time);
            time = game[0];
            AssertPlaces(game, "exit");
            Assert.Equal((0f, 0f), (Element("player").Opacity, Element("lines").Opacity));
        }

        Wait(5);
        Assert.Equal(OptionsScreenUiWriter.ScreenName, _host.TopName);
        Assert.Equal("rowButtons", FocusedName);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_entrance_and_the_exit_last_the_same_time_at_every_frame_rate(int framesPerSecond)
    {
        double step = 1.0 / framesPerSecond;
        void AssertLasts(Func<bool> isRunning)
        {
            TimeSpan start = _host.Time;
            while (isRunning())
                _host.Step(step);
            // The end is seen at the next image, and the wait takes one.
            Assert.InRange((_host.Time - start).TotalSeconds, 32.5 * GameFrame - 0.001, 32.5 * GameFrame + 2 * step);
        }

        Confirm("ButtonConfig1P");
        DataDrivenScreen screen = _host.Top;
        AssertLasts(() => screen.IsCommandSuspended);
        for (int i = 0; i < 3; i++)
            _host.Step(step);
        _host.Step(0.00002, Keys.Escape);
        AssertLasts(() => _host.Top == screen);
    }

    [Fact]
    public void Every_row_stands_where_the_game_draws_it_and_shows_the_action_of_its_button()
    {
        OpenScreen();

        string[] actions =
        {
            "chase", "distance", "close-attack", "ranged-attack", "charge", "guard",
            "character-next", "character-previous", "target-next", "target-previous", "change-view",
        };
        for (int row = 0; row < Rows.Length; row++)
        {
            var place = new Rectangle(32, 36 + 17 * row, 112, 16);
            Assert.Equal(place, Element(ButtonScreenUiWriter.RowElement(Rows[row])).LayoutBounds);
            Assert.Equal(place, Element(ButtonScreenUiWriter.ImageElement(Rows[row])).LayoutBounds);
            Assert.Equal("button-action-" + actions[row], Image(Rows[row]));
        }

        // The line of a row goes from the left of the screen, under the row, to its button on the gamepad.
        for (int row = 0; row < Rows.Length; row++)
        {
            Rectangle line = Element(ButtonScreenUiWriter.LineElement(Rows[row])).LayoutBounds;
            int y = 52 + 17 * row;
            Assert.Equal(32, line.Left);
            Assert.True(line.Top == y || line.Bottom - 1 == y, $"line of row {row}: {line}");

            // Blue for the row that has the focus, yellow for a taken one, to the same button.
            var focused = (MGPolyline)Element(ButtonScreenUiWriter.LineElement(Rows[row]));
            MGPolyline taken = Element(ButtonScreenUiWriter.HeldElement(Rows[row])).TraverseVisualTree().OfType<MGPolyline>().Single();
            Assert.Equal((new Color(128, 128, 255), new Color(255, 255, 128)), (focused.Stroke, taken.Stroke));
            foreach (MGPolyline drawn in new[] { focused, taken })
            {
                float top = drawn.Points.Min(point => point.Y);
                Assert.Equal(LineEnds[row], new Vector2(line.Left, line.Top - top) + drawn.Points[^1]);
            }
        }

        Assert.Equal(new Rectangle(32, 223, 80, 16), Element(ButtonScreenUiWriter.ResetElement).LayoutBounds);
        Assert.Equal(new Rectangle(176, 104, 128, 80), Element("gamepad").LayoutBounds);
        Assert.Equal(new Rectangle(212, 88, 56, 16), Element("player").LayoutBounds);
    }

    [Fact]
    public void Up_and_down_go_through_the_rows_in_a_loop()
    {
        OpenScreen();
        var seen = new List<string?>();
        for (int i = 0; i < 12; i++)
        {
            Press(Keys.Down);
            seen.Add(FocusedName);
            foreach (Buttons button in Rows)
            {
                bool isFocused = FocusedName == ButtonScreenUiWriter.RowElement(button);
                Assert.Equal(isFocused, IsShown(ButtonScreenUiWriter.LitElement(ButtonScreenUiWriter.RowElement(button))));
                Assert.Equal(isFocused, IsShown(ButtonScreenUiWriter.LineElement(button)));
            }
        }

        Assert.Equal(Rows.Skip(1).Select(ButtonScreenUiWriter.RowElement).Append("rowDefaults").Append("rowDPadUp"), seen);
        Press(Keys.Up);
        Assert.Equal("rowDefaults", FocusedName);
    }

    [Fact]
    public void Two_rows_exchange_their_actions_and_no_other_changes()
    {
        OpenScreen();
        Dictionary<Buttons, string> before = Rows.ToDictionary(button => button, Image);
        Select(Buttons.B);
        Press(Keys.Enter);

        // The row is taken: the next one has the focus, and the navigation skips the taken one.
        Assert.Equal("rowX", FocusedName);
        Assert.True(IsShown(ButtonScreenUiWriter.HeldElement(Buttons.B)));
        Press(Keys.Up);
        Assert.Equal("rowDPadDown", FocusedName);

        Select(Buttons.A);
        _host.Step(0.00002, Keys.Enter);
        Assert.True(_host.Top.IsCommandSuspended);
        Assert.Equal((Buttons.A, Buttons.B), (ButtonOf(Player1, "close-attack"), ButtonOf(Player1, "guard")));

        // 15 images to leave, 15 to come back, 24 pixels each. The image changes in between.
        Wait(10);
        foreach (Buttons button in new[] { Buttons.A, Buttons.B })
        {
            Assert.Equal(-240, Element(ButtonScreenUiWriter.SlideElement(button)).RenderTransform.Translation.X, 1f);
            Assert.Equal(1, Element(ButtonScreenUiWriter.MovingElement(button)).Opacity);
            Assert.Equal(before[button], Image(button));
        }

        Wait(12);
        Assert.Equal(before[Buttons.A], Image(Buttons.B));
        Wait(12);
        Assert.False(_host.Top.IsCommandSuspended);
        foreach (Buttons button in Rows)
        {
            Buttons source = button == Buttons.A ? Buttons.B : button == Buttons.B ? Buttons.A : button;
            Assert.Equal(before[source], Image(button));
            Assert.Equal(0, Element(ButtonScreenUiWriter.SlideElement(button)).RenderTransform.Translation.X);
            Assert.Equal(0, Element(ButtonScreenUiWriter.MovingElement(button)).Opacity);
            Assert.False(IsShown(ButtonScreenUiWriter.HeldElement(button)));
        }

        // The copies at the normal colour follow the image of the row.
        Assert.Equal(before[Buttons.B], ((MGImage)Element(ButtonScreenUiWriter.LitElement("rowA"))).SourceName);
        Assert.Equal("rowA", FocusedName);
    }

    [Fact]
    public void Cancel_releases_the_taken_row_and_keeps_the_screen()
    {
        OpenScreen();
        Select(Buttons.Y);
        Press(Keys.Enter);
        Press(Keys.Down);
        Press(Keys.Escape);

        Assert.Equal("ButtonConfig1P", _host.TopName);
        Assert.False(_host.Top.IsCommandSuspended);
        Assert.Equal("rowY", FocusedName);
        Assert.False(IsShown(ButtonScreenUiWriter.HeldElement(Buttons.Y)));
        Assert.Equal(Buttons.Y, ButtonOf(Player1, "charge"));
    }

    [Fact]
    public void The_menus_keep_their_buttons_when_circle_and_cross_are_exchanged()
    {
        OpenScreen();
        Exchange(Buttons.B, Buttons.A);

        Assert.True(_host.PlayerInputs.TryGet(PlayerIndex.One, "guard", out var guard));
        Assert.Equal(Buttons.B, guard.KeyButton.GamePadButton);
        Assert.Equal((Buttons.B, Buttons.A), (_host.MenuButton("Submit"), _host.MenuButton("Cancel")));
    }

    [Fact]
    public void Each_player_has_buttons_of_their_own_and_the_last_row_resets_those_of_one_player()
    {
        OpenScreen();
        Exchange(Buttons.DPadUp, Buttons.Back);
        Assert.Equal(Buttons.DPadUp, ButtonOf(Player2, "chase"));
        Press(Keys.Escape);
        Wait(40);

        _host.GamePads.Add(2);
        Press(Keys.Right);
        OpenScreen(player: 2);
        Assert.Equal("button-action-chase", Image(Buttons.DPadUp));
        Exchange(Buttons.X, Buttons.Y);
        Press(Keys.Escape);
        Wait(40);

        Press(Keys.Left);
        OpenScreen();
        Assert.Equal("button-action-change-view", Image(Buttons.DPadUp));
        Press(Keys.Up);
        Assert.Equal("rowDefaults", FocusedName);
        Press(Keys.Enter);
        Wait(2);
        Assert.Equal("button-action-chase", Image(Buttons.DPadUp));
        Assert.Equal(Buttons.DPadUp, ButtonOf(Player1, "chase"));
        Assert.Equal(Buttons.Y, ButtonOf(Player2, "ranged-attack"));
        Assert.False(File.Exists(_host.SettingsFile));
    }

    // openspec, player-settings-save: the buttons of both players come back after a restart.
    [Fact]
    public void Saved_buttons_come_back_when_the_game_starts_again()
    {
        OpenScreen();
        Exchange(Buttons.LeftShoulder, Buttons.RightTrigger);
        Press(Keys.Escape);
        Wait(40);
        Press(Keys.Down);
        Assert.False(File.Exists(_host.SettingsFile));
        Press(Keys.Enter);
        Wait(40);
        Assert.True(File.Exists(_host.SettingsFile));

        _host.StartSettings();
        Assert.Equal(Buttons.RightTrigger, ButtonOf(Player1, "character-next"));
        Assert.True(_host.PlayerInputs.TryGet(PlayerIndex.One, "character-next", out var action));
        Assert.Equal(Buttons.RightTrigger, action.KeyButton.GamePadButton);
        Assert.Equal(Buttons.LeftShoulder, ButtonOf(Player2, "character-next"));
    }
}
