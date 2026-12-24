using System.Reflection;
using CasaEngine.Engine.Input;
using CasaEngine.Engine.Input.Providers;
using CasaEngine.Framework.Assets.Data;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.UI;
using CasaEngine.Framework.UI.MGUI;
using CasaEngine.Framework.UserSettings;
using CasaEngine.Tests.UI;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Battle.Hud;
using DbzLegendsGame.Menus;
using MGUI.Core.UI;
using MGUI.Shared.Assets;
using MGUI.Shared.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using Xunit;
using ButtonState = Microsoft.Xna.Framework.Input.ButtonState;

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
    private readonly KeyboardManager _keyboard = new();
    private readonly MouseManager _mouse = new();
    private readonly GamePadManager _pads = new();
    private readonly HeldPads _heldPads;
    private bool _isVeilBlack = true;

    /// <param name="project">The folder of the generated project.</param>
    /// <param name="settingsFolder">Where the file of the player is.</param>
    /// <param name="viewWidth">The width of the view, whose height is 240.</param>
    public ScreenHost(string project, string settingsFolder, int viewWidth = 320)
    {
        _project = project;
        _heldPads = new HeldPads(this);
        SettingsFile = Path.Combine(settingsFolder, "settings.json");
        (Desktop, _runtime) = HeadlessUiTestHarness.NewDesktop(viewWidth, 240);
        _runFrame = typeof(UIRoot).GetMethod("RunFrame", BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate<Action<MGDesktop, UINavigationInput, ScreenStack, GameTime>>();

        ButtonsMapping mapping = _menus;
        mapping.Load(Json(TitleScreenUiWriter.InputMappingName + ".buttonsMapping"));
        _navigation = new UINavigationInput(Desktop, mapping) { CancelNotHandled = () => (_stack.Top as DataDrivenScreen)?.ReportCancel() };

        foreach (string file in Directory.GetFiles(Path.Combine(project, TitleScreenUiWriter.ScreensDirectory), "*.uiscreen"))
            _files.Add((string)JObject.Parse(File.ReadAllText(file))["name"]!, file);

        AddImages();
        StartSettings();
        Session = new GameSession(BattleRulesDataWriter.DefaultBattle, Worlds.Add);
    }

    /// <summary>What the screens of the VS mode share, as in a running game.</summary>
    public GameSession Session { get; }

    /// <summary>What the display of a battle shows. To set before it opens.</summary>
    public BattleHudViewModel? Hud { get; set; }

    /// <summary>The worlds the session asked for.</summary>
    public List<string> Worlds { get; } = new();

    /// <summary>The time the music took to fade, each time a screen asked for it, with when.</summary>
    public List<(double Time, float Seconds)> MusicFades { get; } = new();

    /// <summary>What each gamepad holds, by its number from 1.</summary>
    public Dictionary<int, Buttons[]> HeldButtons { get; } = new();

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

    public DataDrivenScreen Open(string name) => Open(name, null);

    public DataDrivenScreen Open(string name, IReadOnlyDictionary<string, string>? parameters)
    {
        string file = _files[name];
        var asset = new UIScreenAsset();
        asset.Load(JObject.Parse(File.ReadAllText(file)));
        _isVeilBlack = true;
        DataDrivenScreen screen = asset.ScreenClassName.Length == 0
            ? new DataDrivenScreen(asset, file, Context(), parameters)
            : CreateClass(asset, file, parameters);
        MGWindow window = screen.BuildWindow(Desktop);
        Desktop.Windows.Add(window);
        _windows.Add(screen, window);
        _names.Add(screen, name);
        typeof(ScreenStack).GetMethod("PushBuilt", AnyInstance)!.Invoke(_stack, new object[] { screen });
        return screen;
    }

    // What DataDrivenScreen.Create does with an envelope of the catalog.
    private DataDrivenScreen CreateClass(UIScreenAsset asset, string file, IReadOnlyDictionary<string, string>? parameters)
    {
        Type type = typeof(VsMenuScreen).Assembly.GetType(asset.ScreenClassName, throwOnError: true)!;
        var screen = (DataDrivenScreen)Activator.CreateInstance(type)!;
        Set(typeof(XamlUIScreenBase), "_asset", asset);
        Set(typeof(XamlUIScreenBase), "_assetFilePath", file);
        Set(typeof(DataDrivenScreen), "_context", Context());
        Set(typeof(DataDrivenScreen), "_givenParameters", parameters);
        if (screen is BattleHudScreen battle)
            battle.Model = Hud ?? throw new InvalidOperationException("The display of a battle needs its model.");
        if (screen is VsMenuScreen menu)
            menu.Menu = NewMenu();
        return screen;

        VsMenuGame NewMenu() => new()
        {
            Session = Session,
            ReadRoster = () => Data<FighterRoster>(FighterRosterWriter.RelativePath),
            ReadSettings = () => Data<TeamSelectSettings>(VsTeamSelectUiWriter.SettingsRelativePath),
            ReadDifficulty = () => BattleDifficulty.Normal,
            Input = new MenuInput(MenuInput.Finder(PlayerInputs), player => GamePads.Contains((int)player + 1)),
            IsSecondGamePadConnected = () => GamePads.Contains(2),
            ResumeBattle = () => Calls.Add("resume"),
            FadeOutMusic = seconds => MusicFades.Add((Time.TotalSeconds, seconds)),
        };

        void Set(Type owner, string field, object? value) => owner.GetField(field, AnyInstance)!.SetValue(screen, value);
    }

    private T Data<T>(string relativePath) where T : class
    {
        var schemas = new TypedDataSchemaRegistry();
        BattleData.Register(schemas);
        return ((TypedDataAsset)typeof(TypedDataSchemaRegistry).GetMethod("ReadDocument", AnyInstance)!.Invoke(schemas, [Json(relativePath)])!).ReadData<T>();
    }

    public bool IsVeilBlack => _isVeilBlack;

    /// <summary>One frame that lasts <paramref name="seconds"/>, with these keys held.</summary>
    public void Step(double seconds, params Keys[] keys) => Step(seconds, default, keys);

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
        _pads.Update(_heldPads, (float)seconds);
        Update(typeof(KeyboardManager), _keyboard, new KeyboardState(keys), false);
        Update(typeof(MouseManager), _mouse, mouse, false);
        Update(typeof(PlayerInputMappings), PlayerInputs, _keyboard, _mouse, _pads, seconds, true);
        _runtime.ApplyFrame(new UpdateBaseArgs(Time, step, mouse, new KeyboardState(keys)));
        _runFrame(Desktop, _navigation, _stack, new GameTime(Time, step));
    }

    private static void Update(Type type, object target, params object[] arguments)
        => type.GetMethod("Update", AnyInstance)!.Invoke(target, arguments);

    private sealed class HeldPads(ScreenHost host) : IGamePadStateProvider
    {
        public GamePadState GetState(PlayerIndex playerIndex, GamePadDeadZone gamePadDeadZone)
        {
            int number = (int)playerIndex + 1;
            return host.GamePads.Contains(number)
                ? new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, host.HeldButtons.GetValueOrDefault(number, []))
                : default;
        }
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
            OpenScreenWithParameters = (name, parameters) =>
            {
                Calls.Add($"open:{name}({string.Join(", ", parameters.Select(value => $"{value.Key}={value.Value}"))})");
                Open(name, parameters);
            },
            ReadScreenParameters = name =>
            {
                var target = new UIScreenAsset();
                target.Load(JObject.Parse(File.ReadAllText(_files[name])));
                return target.Parameters;
            },
            CloseScreen = screen =>
            {
                Calls.Add("close");
                Close(screen);
            },
            ChangeWorld = name => Calls.Add($"world:{name}"),
            PlaySound = _ => Calls.Add("sound"),
            Quit = () => Calls.Add("quit"),
            StartFade = action => _isVeilBlack = action.To != Color.Transparent || action.DurationSeconds != 0,
            IsFadeRunning = () => false,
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
