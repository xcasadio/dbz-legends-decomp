using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Input;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using CasaEngine.Framework.UI;
using CasaEngine.Framework.UI.MGUI;
using CasaEngine.Tests.UI;
using DbzLegendsConverter;
using MGUI.Core.UI;
using MGUI.Core.UI.Containers;
using MGUI.Shared.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>Converts the title screen, then loads and plays it with the engine's DataDrivenScreen on a headless desktop.</summary>
public sealed class TitleScreenUiWriterTests : IDisposable
{
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(10);

    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-title-ui-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly string _projectFile;
    private readonly TitleExeConstants _constants = TitleExeConstants.Read(GameData.File(ConverterInputs.TitleExe));
    private readonly TitleScreenTimeline _timeline;

    // The playing screen: a clock, the fade the engine would draw, and what the screen asked for with its time.
    private readonly MGDesktop _desktop;
    private readonly List<(double Time, string Call)> _calls = new();
    private double _time;
    private double _fadeEnd;
    private readonly HeadlessUiTestHarness.HeadlessRuntime _runtime;
    private Keys[] _heldKeys = Array.Empty<Keys>();
    private UINavigationInput _navigation = null!;
    private MGWindow _window = null!;

    public TitleScreenUiWriterTests()
    {
        _projectFile = ProjectWriter.Write(_output, TitleScreenSource.Read(GameData.File(ConverterInputs.TitleB)), _constants,
            OptionsScreenSource.Read(GameData.File(ConverterInputs.UsagiB), SelectExeConstants.Read(GameData.File(ConverterInputs.SelectExe))),
            BootExeConstants.Read(GameData.File(ConverterInputs.BootExe)),
            MenuMusicSource.Read(ConverterInputs.FindMenuMusic(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!)), ModeSelectSourceTests.Read());
        _timeline = TitleScreenTimeline.From(_constants);
        (_desktop, _runtime) = HeadlessUiTestHarness.NewDesktop(_constants.DisplayWidth, _constants.DisplayHeight);
    }

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    private JObject Json(string relativePath) => JObject.Parse(File.ReadAllText(Path.Combine(_output, relativePath)));

    private Dictionary<string, string> Catalog() => Json("AssetInfos.json")["asset_infos"]!
        .ToDictionary(info => (string)info["name"]!, info => (string)info["file_name"]!);

    private UIScreenAsset LoadAsset()
    {
        var asset = new UIScreenAsset();
        asset.Load(Json(TitleScreenUiWriter.ScreenRelativePath));
        return asset;
    }

    /// <summary>Loads the screen, which runs the engine's checks, and opens it: the open command starts here, at time 0.</summary>
    private DataDrivenScreen Open()
    {
        // The engine's reader of the UI mapping, which refuses a mapping it cannot navigate with.
        var mapping = new ButtonsMapping();
        mapping.Load(Json(TitleScreenUiWriter.InputMappingName + ".buttonsMapping"));
        _navigation = new UINavigationInput(_desktop, mapping);
        DataDrivenScreen? screen = null;
        var context = new UIScreenActionContext
        {
            ScreenExists = name => name == TitleScreenUiWriter.ScreenName,
            WorldExists = name => name == MainMenuWriter.WorldRelativePath,
            AcquireSound = name => throw new InvalidOperationException($"The title screen plays no sound, but asks for '{name}'."),
            IsTopScreen = _ => true,
            OpenScreen = name => Record($"open:{name}"),
            CloseScreen = closed =>
            {
                Record("close");
                closed.Hide();
            },
            ChangeWorld = name =>
            {
                // The next world has its own screens.
                Record($"world:{name}");
                screen!.Hide();
            },
            PlaySound = _ => Record("sound"),
            Quit = () => Record("quit"),
            StartFade = action =>
            {
                Record(action.To == Color.Black ? "fade out" : "fade in");
                _fadeEnd = _time + action.DurationSeconds!.Value;
            },
            IsFadeRunning = () => _time < _fadeEnd,
            HasUIInputMapping = true,
            InputExists = name => _navigation.HasEntry(name),
            WasInputPressed = name => _navigation.WasEntryPressed(name),
        };

        screen = new DataDrivenScreen(LoadAsset(), Path.Combine(_output, TitleScreenUiWriter.ScreenRelativePath), context);
        _window = screen.BuildWindow(_desktop);
        _desktop.Windows.Add(_window);
        return screen;
    }

    private void Record(string call) => _calls.Add((_time, call));

    private void AdvanceTo(DataDrivenScreen screen, double time)
    {
        while (_time < time)
        {
            _time += Step.TotalSeconds;
            TimeSpan now = TimeSpan.FromSeconds(_time);
            _runtime.ApplyFrame(new UpdateBaseArgs(now, Step, default, new KeyboardState(_heldKeys)));
            _navigation.Update(now);
            _desktop.Animations.Update(Step);
            screen.Update(new GameTime());
        }
    }

    /// <summary>One frame with Enter down, then one with it released.</summary>
    private void PressStart(DataDrivenScreen screen)
    {
        _heldKeys = new[] { Keys.Enter };
        AdvanceTo(screen, _time + Step.TotalSeconds / 2);
        _heldKeys = Array.Empty<Keys>();
        AdvanceTo(screen, _time + Step.TotalSeconds / 2);
    }

    private MGElement Element(string name) => _window.GetElementByName(name);

    private float TranslationX(string name) => Element(name).RenderTransform.Translation.X;

    private bool PressStartIsVisible
        => Element(TitleScreenLayout.PressStartElement).Opacity * Element(TitleScreenUiWriter.BlinkElement).Opacity > 0;

    private double EntranceEnd => _timeline.Seconds(_timeline.FadeInFrames + _timeline.SlideFrames);

    // A state change is seen at the next step, and wait_animations and play_animation take a frame each at most.
    private const double Tolerance = 0.05;

    private static IEnumerable<string> ActionTypes(UIScreenAsset asset, string command)
        => asset.UICommands.Single(candidate => candidate.Name == command).Actions.Select(action => action.Type.ToString());

    [Fact]
    public void The_open_command_fades_slides_waits_then_blinks()
    {
        UIScreenAsset asset = LoadAsset();

        Assert.Equal(TitleScreenUiWriter.OpenCommandName, asset.OnOpenCommand);
        Assert.Equal(
            new[] { "FadeScreen", "Animate", "Animate", "Animate", "Animate", "WaitAnimations", "PlayAnimation" },
            ActionTypes(asset, asset.OnOpenCommand));
        Assert.Equal(
            new[] { "Animate", "FadeScreen", "WaitFade", "ChangeWorld" },
            ActionTypes(asset, TitleScreenUiWriter.ExitCommandName));
        Assert.Equal(
            new[] { "Animate", "FadeScreen", "WaitFade", "OpenScreen", "CloseScreen" },
            ActionTypes(asset, TitleScreenUiWriter.RestartCommandName));
        Assert.Equal(TitleScreenUiWriter.RestartCommandName, asset.UIAnimations.Single().CompletedCommand);
    }

    [Fact]
    public void Every_duration_is_its_frame_count_over_the_frame_rate()
    {
        double rate = _constants.FramesPerSecond;
        UIScreenAsset asset = LoadAsset();
        List<UIScreenActionData> open = asset.UICommands.Single(command => command.Name == TitleScreenUiWriter.OpenCommandName).Actions.ToList();

        Assert.Equal(16 / rate, open[0].DurationSeconds!.Value, 5);
        Assert.All(open.Where(action => action.Type == UIScreenActionType.Animate), action =>
        {
            Assert.Equal(16 / rate, action.DelaySeconds!.Value, 5);
            Assert.Equal(4 / rate, action.DurationSeconds!.Value, 5);
        });

        JToken blink = Json(TitleScreenUiWriter.ScreenRelativePath)["ui_animations"]![0]!["animation"]!["root"]!;
        Assert.Equal(24, (int)blink["repeatCount"]!);
        Assert.Equal(TitleScreenUiWriter.BlinkElement, (string)blink["element"]!);
        double[] delays = blink["children"]!.Where(child => (string)child["kind"]! == "Delay")
            .Select(child => TimeSpan.Parse((string)child["duration"]!).TotalSeconds).ToArray();
        Assert.Equal(2, delays.Length);
        Assert.All(delays, delay => Assert.Equal(8 / rate, delay, 5));
    }

    [Fact]
    public void The_layers_start_off_the_screen_and_slide_in_after_the_fade()
    {
        DataDrivenScreen screen = Open();
        Assert.Equal((0, "fade in"), Assert.Single(_calls));

        double slideStart = _timeline.Seconds(_timeline.FadeInFrames);
        AdvanceTo(screen, slideStart - Tolerance);
        Assert.Equal(-320, TranslationX("logo"));
        Assert.Equal(320, TranslationX("copyright"));
        Assert.Equal(-320, TranslationX("bandUpper"));
        Assert.Equal(320, TranslationX("bandLower"));

        AdvanceTo(screen, (slideStart + EntranceEnd) / 2);
        Assert.InRange(TranslationX("logo"), -200, -120);

        AdvanceTo(screen, EntranceEnd + Tolerance);
        Assert.All(new[] { "logo", "copyright", "bandUpper", "bandLower" }, name => Assert.Equal(0, TranslationX(name)));
    }

    [Fact]
    public void Press_start_blinks_hidden_first_until_the_title_starts_again()
    {
        DataDrivenScreen screen = Open();
        AdvanceTo(screen, EntranceEnd);
        double period = _timeline.Seconds(_timeline.BlinkPeriodFrames);

        for (int half = 0; half < 2 * _timeline.BlinkCycles; half++)
        {
            AdvanceTo(screen, EntranceEnd + (half + 0.5) * period);
            Assert.Equal(half % 2 == 1, PressStartIsVisible);
        }

        double idleEnd = EntranceEnd + _timeline.Seconds(400); // The limit of the game, 401, is the frame after the last toggle.
        double fadeOut = _timeline.Seconds(_timeline.FadeOutFrames);
        while (_calls.Count == 1)
            AdvanceTo(screen, _time + Step.TotalSeconds / 2);
        AdvanceTo(screen, _time + Step.TotalSeconds / 2); // An action shows on the next frame.
        Assert.False(PressStartIsVisible);
        AdvanceTo(screen, idleEnd + fadeOut + 1);
        Assert.Equal(new[] { "fade in", "fade out", "open:Title", "close" }, _calls.Select(call => call.Call));
        Assert.InRange(_calls[1].Time, idleEnd - Tolerance, idleEnd + Tolerance);
        Assert.InRange(_calls[2].Time, idleEnd + fadeOut - Tolerance, idleEnd + fadeOut + Tolerance);
    }

    // PRESS START is drawn only in state 3: it goes when Start is pressed, although its blink still runs under the fade.
    [Fact]
    public void Start_hides_press_start_fades_out_and_goes_to_the_menus_once()
    {
        DataDrivenScreen screen = Open();
        AdvanceTo(screen, EntranceEnd + _timeline.Seconds(_timeline.BlinkPeriodFrames) * 1.5);
        Assert.True(PressStartIsVisible);

        PressStart(screen);
        double pressed = _time;
        double closing = pressed + _timeline.Seconds(_timeline.FadeOutFrames);
        while (_time < closing - Tolerance)
        {
            AdvanceTo(screen, _time + Step.TotalSeconds / 2);
            Assert.False(PressStartIsVisible, $"PRESS START shows {_time - pressed:0.00} s after Start.");
        }

        AdvanceTo(screen, _time + 25);
        Assert.Equal(new[] { "fade in", "fade out", "world:MainMenu.world" }, _calls.Select(call => call.Call));
        Assert.InRange(_calls[1].Time, pressed - Tolerance, pressed + Tolerance);
        Assert.InRange(_calls[2].Time, closing - Tolerance, closing + Tolerance);
    }

    [Fact]
    public void Start_does_nothing_during_the_entrance()
    {
        DataDrivenScreen screen = Open();
        while (_time < EntranceEnd - Tolerance)
            PressStart(screen);

        AdvanceTo(screen, EntranceEnd + 2);
        Assert.Equal(new[] { "fade in" }, _calls.Select(call => call.Call));
    }

    // Group origin on screen = (0xa8 + x / 2, 0x80), and a sprite's corner = the origin + its local position - 128.
    [Fact]
    public void The_images_stand_where_the_game_draws_them()
    {
        Open();

        Assert.Equal(new[] { new Point(0, 8), new Point(0, 16), new Point(160, 16), new Point(160, 8) }, Corners("logo"));
        Assert.Equal(new[] { new Point(0, 192), new Point(0, 232), new Point(161, 232), new Point(161, 192) }, Corners("copyright"));
        Assert.Equal(new[] { new Point(0, 0) }, Corners("backgroundLeft"));
        Assert.Equal(new[] { new Point(256, 0) }, Corners("backgroundRight"));
        Assert.Equal(new[] { new Point(80, 168) }, Corners(TitleScreenUiWriter.BlinkElement));
        Assert.Equal(new[] { new Point(0, 0) }, Corners("bandUpper"));
        Assert.Equal(new[] { new Point(0, 0xbc) }, Corners("bandLower"));

        Assert.Equal(new Vector2(128, 128), TitleScreenLayout.GroupOriginOnScreen(_constants.LogoXBias, _constants));
        Assert.Equal(new Vector2(384, 128), TitleScreenLayout.GroupOriginOnScreen(_constants.BackgroundRightX, _constants));
    }

    // One texel a pixel, but for the two left parts of the copyright: without their white line they still reach the right ones.
    [Fact]
    public void The_images_fill_the_size_the_game_draws()
    {
        Open();

        MGImage left = Images("backgroundLeft").Single();
        Assert.Equal((256, 240), (left.PreferredWidth, left.PreferredHeight));
        Assert.Equal(new int?[] { 161, 161, 160, 160 }, Images("copyright").Select(image => image.PreferredWidth));
        Assert.All(_window.TraverseVisualTree<MGImage>(), image => Assert.Equal(Stretch.Fill, image.Stretch));

        JToken sprite = Json(Catalog()["title-copyright-0"])["location"]!;
        Assert.Equal((160, 40), ((int)sprite["w"]!, (int)sprite["h"]!));

        Dictionary<string, string> catalog = Catalog();
        Assert.All(_window.TraverseVisualTree<MGImage>().Where(image => image.PreferredWidth != 161), image =>
        {
            JToken location = Json(catalog[image.SourceName])["location"]!;
            Assert.Equal((image.PreferredWidth, image.PreferredHeight), ((int?)location["w"], (int?)location["h"]));
        });
    }

    private IEnumerable<MGImage> Images(string layer) => Element(layer).TraverseVisualTree<MGImage>();

    private Point[] Corners(string layer)
        => Images(layer).Select(image => new Point(MGCanvas.GetLeft(image)!.Value, MGCanvas.GetTop(image)!.Value)).ToArray();

    // The bands darken by 0x60 / 0x80 of white, over the background and under the text.
    [Fact]
    public void The_bands_are_subtractive_at_75_percent_between_the_background_and_the_text()
    {
        Open();

        foreach (MGImage band in Images("bandUpper").Concat(Images("bandLower")))
        {
            Assert.Equal(BlendType.Subtractive, band.BlendMode);
            Assert.Equal(new Color(191, 191, 191, 255), band.TextureColor);
        }

        Assert.All(Images("logo"), image => Assert.NotEqual(BlendType.Subtractive, image.BlendMode));
        Assert.Equal(
            new[] { "backgroundLeft", "backgroundRight", "bandUpper", "bandLower", "logo", "copyright", "pressStart" },
            Element("logo").Parent.GetChildren().Select(layer => layer.Name));
    }

    [Fact]
    public void Every_image_names_a_catalogued_sprite_file()
    {
        Open();
        Dictionary<string, string> catalog = Catalog();
        List<MGImage> images = _window.TraverseVisualTree<MGImage>().ToList();

        Assert.Equal(11 + 2, images.Count);
        Assert.All(images, image => Assert.True(
            catalog.TryGetValue(image.SourceName, out string? file) && File.Exists(Path.Combine(_output, file)), image.SourceName));
    }

    [Fact]
    public void The_project_opens_the_screen_over_an_empty_black_world_at_320_by_240()
    {
        JObject project = JObject.Parse(File.ReadAllText(_projectFile));
        Dictionary<string, string> catalog = Catalog();

        Assert.Equal(TitleScreenUiWriter.ScreenRelativePath, catalog[(string)project["FirstScreenName"]!]);
        Assert.True(catalog.ContainsKey((string)project["UIInputMapping"]!));
        Assert.Equal(320, (int)project["VirtualResolution"]!["Width"]!);
        Assert.Equal(240, (int)project["VirtualResolution"]!["Height"]!);
        Assert.Equal("IntegerFit", (string)project["VirtualResolution"]!["Mode"]!);
        Assert.True((bool)project["VirtualResolution"]!["ScaleUI"]!);

        JObject document = Json((string)project["FirstWorldLoaded"]!);
        var world = new World();
        world.Load(document);
        Assert.Equal(Color.Black, world.EnvironmentSettings.BackgroundColor);
        JToken entity = Assert.Single(document["entity_references"]!)["entity"]!;
        Assert.Equal(nameof(Camera2dComponent), (string)entity["root_component"]!["type"]!);
    }

    [Fact]
    public void The_exit_input_is_the_Start_button_or_Enter()
    {
        var mapping = new ButtonsMapping();
        mapping.Load(Json(TitleScreenUiWriter.InputMappingName + ".buttonsMapping"));
        InputMapping start = mapping.Buttons.Single(entry => entry.Name == TitleScreenUiWriter.StartInputName);

        Assert.Equal(InputDevices.GamePad, start.KeyButton.InputDevice);
        Assert.Equal(Buttons.Start, start.KeyButton.GamePadButton);
        Assert.Equal(Keys.Enter, start.AlternativeKeyButton.Key);
    }

    [Fact]
    public void The_title_uses_no_cutscene_and_no_other_input_mapping()
    {
        Assert.Equal(MainMenuWriter.CutsceneRelativePath,
            Path.GetRelativePath(_output, Assert.Single(Directory.GetFiles(_output, "*.cutscene", SearchOption.AllDirectories))));
        Assert.DoesNotContain("startup_cutscene_asset_id", File.ReadAllText(Path.Combine(_output, ProjectWriter.WorldRelativePath)));
        Assert.Equal(new[] { GameInputWriter.RelativePath, TitleScreenUiWriter.InputMappingName + ".buttonsMapping" },
            Directory.GetFiles(_output, "*.buttonsMapping", SearchOption.AllDirectories).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void The_timeline_comes_from_the_constants_of_TITLE_EXE()
    {
        Assert.Equal(16, _timeline.FadeInFrames);    // 0x80 / 8
        Assert.Equal(4, _timeline.SlideFrames);      // 0x280 / 0xa0, and 0x140 / 0x50 for the bands
        Assert.Equal(8, _timeline.BlinkPeriodFrames);
        Assert.Equal(25, _timeline.BlinkCycles);     // 0x191 - 1 frames, by 16
        Assert.Equal(16, _timeline.FadeOutFrames);   // 0x80 / 8
    }
}
