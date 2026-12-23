using System.Reflection;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.UI;
using CasaEngine.Framework.UI.MGUI;
using CasaEngine.Framework.UserSettings;
using CasaEngine.Tests.UI;
using DbzLegendsConverter;
using MGUI.Core.UI;
using MGUI.Shared.Assets;
using MGUI.Shared.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>
/// Opens the screens of a generated project on a headless desktop and plays the frame of the engine's <c>UIRoot</c>, with its
/// real screen stack, its real input mapping and the real service of the player settings on a folder of the test.
/// </summary>
/// <remarks>
/// The engine opens its internal members to its own tests only, so the few this needs are reached by reflection: a member
/// renamed in the engine fails here with its name.
/// </remarks>
internal sealed class ScreenHost : IDisposable
{
    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private readonly string _project;
    private readonly HeadlessUiTestHarness.HeadlessRuntime _runtime;
    private readonly ScreenStack _stack = new(null);
    private readonly UINavigationInput _navigation;
    private readonly object _memory = Activator.CreateInstance(EngineType("CasaEngine.Framework.UI.ScreenMemory"), nonPublic: true)!;
    private readonly Action<MGDesktop, UINavigationInput, ScreenStack, GameTime> _runFrame;
    private readonly Dictionary<IUIScreen, MGWindow> _windows = new();
    private readonly Dictionary<IUIScreen, string> _names = new();
    private readonly Dictionary<string, string> _files = new();
    private readonly ButtonsMapping _menus = new();
    private bool _isVeilBlack = true;

    // A fade follows the time of the game, which a new world starts again.
    private TimeSpan _fadeTime;
    private TimeSpan _fadeEnd;

    /// <param name="project">The folder of the generated project.</param>
    /// <param name="settingsFolder">Where the file of the player is.</param>
    public ScreenHost(string project, string settingsFolder)
    {
        _project = project;
        SettingsFile = Path.Combine(settingsFolder, "settings.json");
        (Desktop, _runtime) = HeadlessUiTestHarness.NewDesktop(320, 240);
        _runFrame = typeof(UIRoot).GetMethod("RunFrame", BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate<Action<MGDesktop, UINavigationInput, ScreenStack, GameTime>>();

        ButtonsMapping mapping = _menus;
        mapping.Load(Json(TitleScreenUiWriter.InputMappingName + ".buttonsMapping"));
        _navigation = new UINavigationInput(Desktop, mapping) { CancelNotHandled = () => (_stack.Top as DataDrivenScreen)?.ReportCancel() };

        foreach (string file in Directory.GetFiles(Path.Combine(project, TitleScreenUiWriter.ScreensDirectory), "*.uiscreen"))
            _files.Add((string)JObject.Parse(File.ReadAllText(file))["name"]!, file);

        AddImages();
        StartSettings();
    }

    public MGDesktop Desktop { get; }

    /// <summary>What the screens asked of the game, except the screens this host opens.</summary>
    public List<string> Calls { get; } = new();

    public UserSettingsService Settings { get; } = new();

    public string SettingsFile { get; }

    /// <summary>The numbers of the gamepads that are connected, from 1 to 4.</summary>
    public HashSet<int> GamePads { get; } = new() { 1 };

    public TimeSpan Time { get; private set; }

    /// <summary>The gamepad button of an action of the menus.</summary>
    public Buttons MenuButton(string name) => _menus.Buttons.Single(entry => entry.Name == name).KeyButton.GamePadButton;

    public DataDrivenScreen Top => (DataDrivenScreen)_stack.Top;

    public string TopName => _names[Top];

    public MGWindow Window(IUIScreen screen) => _windows[screen];

    public JObject Json(string relativePath) => JObject.Parse(File.ReadAllText(Path.Combine(_project, relativePath)));

    public void Dispose()
    {
        while (_stack.Top != null)
            Close(_stack.Top);
    }

    /// <summary>What the engine does when a game starts: the defaults of the project, then the file of the player.</summary>
    /// <param name="audio">The sound of the game, which a setting may drive.</param>
    public void StartSettings(AudioService? audio = null)
    {
        PlayerInputs = LoadPlayerInputs();
        var declaration = new UserSettingsAsset();
        declaration.Load(Json(PlayerSettingsWriter.RelativePath));

        object kind = EngineType("CasaEngine.Framework.SaveGames.UserFileKind").GetProperty("UserSettings")!.GetValue(null)!;
        object storage = Activator.CreateInstance(EngineType("CasaEngine.Framework.SaveGames.SaveGameFileStorage"),
            AnyInstance, null, new[] { Path.GetDirectoryName(SettingsFile)!, kind }, null)!;
        object targets = Activator.CreateInstance(
            EngineType("CasaEngine.Framework.UserSettings.UserSettingTargets"), new object?[] { audio })!;
        typeof(UserSettingsService).GetMethod("Start", AnyInstance)!.Invoke(Settings, new[] { declaration, storage, targets, PlayerInputs });
    }

    /// <summary>The buttons of each player, as the engine loads them from the project.</summary>
    public PlayerInputMappings PlayerInputs { get; private set; } = null!;

    private PlayerInputMappings LoadPlayerInputs()
    {
        var mappings = (PlayerInputMappings)Activator.CreateInstance(
            typeof(PlayerInputMappings), AnyInstance, null, new object[] { new InputMappingManager() }, null)!;
        mappings.Load(() =>
        {
            var copy = new ButtonsMapping();
            copy.Load(Json(GameInputWriter.RelativePath));
            return copy;
        });
        return mappings;
    }

    public DataDrivenScreen Open(string name)
    {
        string file = _files[name];
        var asset = new UIScreenAsset();
        asset.Load(JObject.Parse(File.ReadAllText(file)));
        _isVeilBlack = true;
        var screen = new DataDrivenScreen(asset, file, Context());
        MGWindow window = screen.BuildWindow(Desktop);
        Desktop.Windows.Add(window);
        _windows.Add(screen, window);
        _names.Add(screen, name);
        typeof(ScreenStack).GetMethod("PushBuilt", AnyInstance)!.Invoke(_stack, new object[] { screen });
        return screen;
    }

    public bool IsVeilBlack => _isVeilBlack;

    /// <summary>One frame that lasts <paramref name="seconds"/>, with these keys held.</summary>
    public void Step(double seconds, params Keys[] keys) => Step(seconds, default, keys);

    /// <summary>
    /// The first frame of a new world: the time of the game starts there, but the UI takes all the time since the game started
    /// (CasaEngine ADR-0082).
    /// </summary>
    public void StepFirstFrameOfWorld(double secondsSinceStart)
    {
        _fadeTime -= TimeSpan.FromSeconds(secondsSinceStart);
        Step(secondsSinceStart);
    }

    /// <summary>A click of the left button at a place of the screen.</summary>
    public void Click(Point place, double seconds)
    {
        MouseState Mouse(ButtonState left) => new(place.X, place.Y, 0, left,
            ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
        Step(seconds, Mouse(ButtonState.Released));
        Step(seconds, Mouse(ButtonState.Pressed));
        Step(seconds, Mouse(ButtonState.Released));
        Step(seconds, Mouse(ButtonState.Released));
    }

    private void Step(double seconds, MouseState mouse, params Keys[] keys)
    {
        TimeSpan step = TimeSpan.FromSeconds(seconds);
        Time += step;
        _fadeTime += step;
        _runtime.ApplyFrame(new UpdateBaseArgs(Time, step, mouse, new KeyboardState(keys)));
        _runFrame(Desktop, _navigation, _stack, new GameTime(Time, step));
    }

    private void Close(IUIScreen screen)
    {
        typeof(ScreenStack).GetMethod("RemoveBuilt", AnyInstance)!.Invoke(_stack, new object[] { screen });
        screen.Hide();
        Desktop.Windows.Remove(_windows[screen]);
        _windows.Remove(screen);
    }

    private UIScreenActionContext Context()
    {
        var context = new UIScreenActionContext
        {
            ScreenExists = _files.ContainsKey,
            WorldExists = name => name == MainMenuWriter.WorldRelativePath,
            AcquireSound = name => throw new InvalidOperationException($"No sound, but the screen asks for '{name}'."),
            IsTopScreen = screen => _stack.Top == screen,
            OpenScreen = name =>
            {
                Calls.Add($"open:{name}");
                Open(name);
            },
            CloseScreen = screen =>
            {
                Calls.Add("close");
                Close(screen);
            },
            ChangeWorld = name => Calls.Add($"world:{name}"),
            PlaySound = _ => Calls.Add("sound"),
            Quit = () => Calls.Add("quit"),
            StartFade = action =>
            {
                _isVeilBlack = action.To != Color.Transparent || action.DurationSeconds != 0;
                _fadeEnd = _fadeTime + TimeSpan.FromSeconds(action.DurationSeconds!.Value);
            },
            IsFadeRunning = () => _fadeTime < _fadeEnd,
            HasUIInputMapping = true,
            InputExists = name => _navigation.HasEntry(name),
            WasInputPressed = name => _navigation.WasEntryPressed(name),
            UserSettings = Settings,
            IsGamePadConnected = GamePads.Contains,
        };
        typeof(UIScreenActionContext).GetProperty("Memory", AnyInstance)!.SetValue(context, _memory);
        return context;
    }

    // The engine finds a sprite of the project by its name; without a graphics device, only its size is known.
    private void AddImages()
    {
        string folder = Path.Combine(_project, "Sprites");
        if (!Directory.Exists(folder))
            return;

        foreach (string file in Directory.GetFiles(folder, "*.sprite"))
        {
            JObject sprite = JObject.Parse(File.ReadAllText(file));
            Desktop.Resources.AddTexture((string)sprite["name"]!,
                new MGTextureData(new SpriteSize((int)sprite["location"]!["w"]!, (int)sprite["location"]!["h"]!)));
        }
    }

    private sealed record SpriteSize(int Width, int Height) : IUIImageResource
    {
        public bool IsDisposed => false;
    }

    private static Type EngineType(string name) => typeof(DataDrivenScreen).Assembly.GetType(name, throwOnError: true)!;
}
