using System.Globalization;
using CasaEngine.EditorServices;
using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.EditorServices.ScreenEditor.Xaml;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Input;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Rendering.ScreenEffects;
using CasaEngine.Framework.UI.MGUI;
using MGUI.Core.UI.Animation;
using MGUI.Core.UI.Animation.Composition;
using MGUI.Core.UI.Animation.KeyFrames;
using MGUI.Core.UI.Animation.Targets;
using MGUI.Shared.Input.Semantic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the title screen as an animated UI screen (design, decision 8): its XAML, its <c>.uiscreen</c> envelope and the
/// UI input mapping, with the engine's own serializers. Every duration is in seconds: the frame counts of
/// UpdateTitleScreen @ 0x80021E28 (<see cref="TitleScreenTimeline"/>) over the measured frame rate.
/// </summary>
public static class TitleScreenUiWriter
{
    public const string ScreensDirectory = "Screens";
    public const string ScreenName = "Title";
    public const string InputMappingName = "ui-input";
    public const string StartInputName = "start";
    public const string OpenCommandName = "Open";
    public const string ExitCommandName = "Exit";

    /// <summary>What the title screen does at its idle limit: it starts again, where the game shows its demonstration first.</summary>
    public const string RestartCommandName = "Restart";
    public const string BlinkAnimationName = "Blink";

    /// <summary>The element that blinks, inside <see cref="TitleScreenLayout.PressStartElement"/>, which the exit hides.</summary>
    public const string BlinkElement = "pressStartBlink";

    private const string XamlFileName = "title.xaml";
    public static readonly string ScreenRelativePath = Path.Combine(ScreensDirectory, "title.uiscreen");
    public static readonly string XamlRelativePath = Path.Combine(ScreensDirectory, XamlFileName);

    /// <summary>Writes the screen and the project's UI input mapping, and adds both to the catalog.</summary>
    /// <param name="startWorld">The world Start loads.</param>
    /// <param name="menus">The buttons and the repeat of the menus, for the mapping.</param>
    public static void Write(IReadOnlyList<TitleScreenLayer> layers, TitleExeConstants constants, string startWorld, OptionsScreenMotion menus)
    {
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(constants);

        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, ScreensDirectory));
        File.WriteAllText(Path.Combine(EngineEnvironment.ProjectPath, XamlRelativePath),
            new UIScreenXamlSerializer().Serialize(BuildDocument(layers, constants)));

        // UIScreenAsset has no id constructor: its id changes from run to run (tasks.md, open points).
        UIScreenAsset screen = BuildScreen(layers, constants, startWorld);
        EditorAssetWriterService.SaveAsset(ScreenRelativePath, screen);
        EditorAssetCatalogService.Add(screen.Id, ScreenName, ScreenRelativePath);

        WriteInputMapping(constants, menus);
    }

    private static UIScreenDocument BuildDocument(IReadOnlyList<TitleScreenLayer> layers, TitleExeConstants constants)
    {
        UIScreenNode window = Window(new Point(constants.DisplayWidth, constants.DisplayHeight));
        var panel = new UIScreenNode("OverlayPanel");
        window.AddChild(panel);
        Color band = TitleScreenLayout.BandColor(constants);
        foreach (TitleScreenLayer layer in layers)
        {
            UIScreenNode canvas = Canvas(layer.ElementName);
            panel.AddChild(canvas);

            // Where the entrance starts: a delayed animation writes nothing before its delay ends.
            if (layer.StartOffsetX != 0)
                canvas.SetProperty("RenderTransform", $"<RenderTransform Translation=\"{Text(layer.StartOffsetX)},0\" />", "xaml");

            UIScreenNode images = canvas;
            if (layer.ElementName == TitleScreenLayout.PressStartElement)
            {
                images = Canvas(BlinkElement);
                images.SetProperty("Opacity", "0");
                canvas.AddChild(images);
            }

            foreach (TitleScreenImage image in layer.Images)
            {
                var node = new UIScreenNode("Image");
                node.SetProperty("SourceName", image.SpriteName);
                // The size on the screen, one pixel more each way than the sprite's rectangle (TitleScreenAssetWriter).
                node.SetProperty("Stretch", "Fill");
                node.SetProperty("Width", Text(image.Size.X));
                node.SetProperty("Height", Text(image.Size.Y));
                node.SetProperty("CanvasLeft", Text(image.Position.X));
                node.SetProperty("CanvasTop", Text(image.Position.Y));
                if (layer.IsBand)
                {
                    node.SetProperty("BlendType", "Subtractive");
                    node.SetProperty("TextureColor", $"#{band.R:X2}{band.G:X2}{band.B:X2}");
                }

                images.AddChild(node);
            }
        }

        var document = new UIScreenDocument();
        document.SetRoot(window);
        return document;
    }

    /// <summary>A black window of the size of the screen, with nothing of its own to see.</summary>
    internal static UIScreenNode Window(Point size)
    {
        var window = new UIScreenNode("Window");
        window.SetProperty("Left", "0");
        window.SetProperty("Top", "0");
        window.SetProperty("Width", Text(size.X));
        window.SetProperty("Height", Text(size.Y));
        window.SetProperty("WindowStyle", "None");
        window.SetProperty("IsCloseButtonVisible", "False");
        window.SetProperty("CanCloseWindow", "False");
        window.SetProperty("BorderThickness", "0");
        window.SetProperty("Padding", "0");
        window.SetProperty("Background", "Black");
        return window;
    }

    internal static UIScreenNode Canvas(string name) => new("Canvas") { Name = name };

    private static UIScreenAsset BuildScreen(IReadOnlyList<TitleScreenLayer> layers, TitleExeConstants constants, string startWorld)
    {
        TitleScreenTimeline timeline = TitleScreenTimeline.From(constants);
        var screen = new UIScreenAsset
        {
            Name = ScreenName,
            SourceXamlFile = XamlFileName,
            PreviewResolution = new Point(constants.DisplayWidth, constants.DisplayHeight),
            IsModal = true,
            FillView = true,
            OnOpenCommand = OpenCommandName,
        };

        // States 0 to 2: the fade in, then the slides. wait_animations holds the list, and the inputs with it, until the
        // slides end: Start acts only from state 3, as in the game (author decision of 2026-12-23).
        var open = new UIScreenCommandData { Name = OpenCommandName };
        open.Actions.Add(Fade(Color.Black, Color.Transparent, timeline.Seconds(timeline.FadeInFrames)));
        foreach (TitleScreenLayer layer in layers.Where(layer => layer.StartOffsetX != 0))
        {
            open.Actions.Add(new UIScreenActionData
            {
                Type = UIScreenActionType.Animate,
                Target = layer.ElementName,
                Property = UIBuiltInAnimationTargets.Paths.RenderTransformTranslation,
                AnimationFrom = new UIScreenAnimationValue(new float[] { layer.StartOffsetX, 0 }),
                AnimationTo = new UIScreenAnimationValue(new float[] { 0, 0 }),
                DelaySeconds = timeline.Seconds(TitleScreenTimeline.InitialisationFrames + timeline.FadeInFrames),
                DurationSeconds = timeline.Seconds(timeline.SlideFrames),
            });
        }

        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.PlayAnimation, Target = BlinkAnimationName });
        screen.UICommands.Add(open);

        // Start leaves the title for the menus, whose world takes the place of this one and of its screen.
        UIScreenCommandData exit = BuildFadeOut(ExitCommandName, timeline);
        exit.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.ChangeWorld, Target = startWorld });
        screen.UICommands.Add(exit);

        // The end of the blink is dropped while the exit on Start runs. A new title screen opens, then this one goes.
        UIScreenCommandData restart = BuildFadeOut(RestartCommandName, timeline);
        restart.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.OpenScreen, Target = ScreenName });
        restart.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.CloseScreen });
        screen.UICommands.Add(restart);

        screen.UIAnimations.Add(new UIScreenAnimationData
        {
            Name = BlinkAnimationName,
            Animation = BuildBlink(timeline),
            CompletedCommand = RestartCommandName,
        });
        screen.InputCommands.Add(new UIScreenInputCommandData { Input = StartInputName, Command = ExitCommandName });
        return screen;
    }

    // State 4: PRESS START is drawn only in state 3, so it goes at once; then the fade out.
    private static UIScreenCommandData BuildFadeOut(string name, TitleScreenTimeline timeline)
    {
        var exit = new UIScreenCommandData { Name = name };
        exit.Actions.Add(new UIScreenActionData
        {
            Type = UIScreenActionType.Animate,
            Target = TitleScreenLayout.PressStartElement,
            Property = UIBuiltInAnimationTargets.Paths.Opacity,
            AnimationTo = new UIScreenAnimationValue(0f),
            DurationSeconds = 0f,
        });
        exit.Actions.Add(Fade(Color.Transparent, Color.Black, timeline.Seconds(timeline.FadeOutFrames)));
        exit.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitFade });
        return exit;
    }

    /// <summary>
    /// State 3: PRESS START toggles every <see cref="TitleScreenTimeline.BlinkPeriodFrames"/>, hidden first, until the idle
    /// limit. The end of the animation is the idle exit.
    /// </summary>
    private static JObject BuildBlink(TitleScreenTimeline timeline)
    {
        // Rounded once: the serialized TimeSpan is what the engine plays.
        TimeSpan period = TimeSpan.FromSeconds(timeline.BlinkPeriodFrames / timeline.FramesPerSecond);
        // Each half sets its state when it begins: MGUI starts no child placed at the very end of an iteration that repeats.
        // RepeatCount counts the iterations after the first.
        var blink = new UISequenceAnimation { RepeatCount = timeline.BlinkCycles - 1 }
            .Append(SetOpacity(0f))
            .AppendDelay(period)
            .Append(SetOpacity(1f))
            .AppendDelay(period);
        UIPropertyAnimation<float> lastHide = SetOpacity(0f);
        UISequenceAnimation root = new UISequenceAnimation()
            .Append(blink)
            .Append(lastHide)
            .AppendDelay(TimeSpan.FromSeconds(timeline.IdleTailFrames / timeline.FramesPerSecond));

        return JObject.Parse(UIAnimationSerializer.Serialize(root,
            new Dictionary<UIAnimation, string> { [blink] = BlinkElement, [lastHide] = BlinkElement }));
    }

    private static UIPropertyAnimation<float> SetOpacity(float value)
        => new(UIBuiltInAnimationTargets.Paths.Opacity) { To = value, Duration = TimeSpan.Zero };

    // The game multiplies the colours by its fade level, which a black veil of the opposite alpha does.
    internal static UIScreenActionData Fade(Color from, Color to, float seconds) => new()
    {
        Type = UIScreenActionType.FadeScreen,
        Layer = ScreenEffectLayer.AboveUI,
        BlendMode = SpriteBlendMode.AlphaBlend,
        From = from,
        To = to,
        DurationSeconds = seconds,
    };

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The Start bit of the PSX pad word (docs/tasks/SDK_PAD_INPUT.md, pad mask table: 0x0800 is Start).</summary>
    public const int PadStartBit = 0x800;

    /// <summary>
    /// The gamepad button that leaves the title screen: the bit UpdateTitleScreen tests in the newly pressed buttons
    /// (<see cref="TitleExeConstants.StartButtonMask"/>, 0x80022160) must be the pad's Start bit.
    /// </summary>
    /// <exception cref="InvalidDataException">The executable tests another bit.</exception>
    public static Buttons StartButton(TitleExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);
        if (constants.StartButtonMask != PadStartBit)
            throw new InvalidDataException(
                $"The title screen leaves on pad bit 0x{constants.StartButtonMask:X}, not on Start (0x{PadStartBit:X}); the converter maps only Start.");

        return Buttons.Start;
    }

    /// <summary>
    /// The Start button of the pad (<see cref="StartButton"/>), with Enter as the keyboard alternative, and the navigation
    /// actions of the menus: Circle confirms, Cross cancels, and a held direction repeats as in the game. The keyboard keeps
    /// the keys MGUI gives these actions when a project has no mapping (InputActionMapper).
    /// </summary>
    private static void WriteInputMapping(TitleExeConstants constants, OptionsScreenMotion menus)
    {
        var mapping = new ButtonsMapping
        {
            Name = InputMappingName,
            RepeatInitialDelayMs = (int)MathF.Round(menus.RepeatDelay * 1000),
            RepeatIntervalMs = (int)MathF.Round(menus.RepeatInterval * 1000),
        };
        mapping.Buttons.Add(Entry(StartInputName, StartButton(constants), Keys.Enter));
        mapping.Buttons.Add(Entry(nameof(InputAction.Submit), menus.SubmitButton, Keys.Enter));
        mapping.Buttons.Add(Entry(nameof(InputAction.Cancel), menus.CancelButton, Keys.Escape));
        mapping.Buttons.Add(Entry(nameof(InputAction.NavigateUp), Buttons.DPadUp, Keys.Up));
        mapping.Buttons.Add(Entry(nameof(InputAction.NavigateDown), Buttons.DPadDown, Keys.Down));
        mapping.Buttons.Add(Entry(nameof(InputAction.NavigateLeft), Buttons.DPadLeft, Keys.Left));
        mapping.Buttons.Add(Entry(nameof(InputAction.NavigateRight), Buttons.DPadRight, Keys.Right));

        string relativePath = InputMappingName + ".buttonsMapping";
        EditorAssetWriterService.SaveAsset(relativePath, mapping);
        EditorAssetCatalogService.Add(mapping.Id, InputMappingName, relativePath);
    }

    private static InputMapping Entry(string name, Buttons button, Keys key) => new()
    {
        Name = name,
        GamePadNumber = PlayerIndex.One,
        ButtonBehavior = ButtonBehaviors.DigitalInput,
        KeyButton = new KeyButton(button),
        AlternativeKeyButton = new KeyButton(key),
    };
}
