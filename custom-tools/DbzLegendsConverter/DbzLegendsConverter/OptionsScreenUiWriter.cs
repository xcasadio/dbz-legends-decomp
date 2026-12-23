using System.Globalization;
using CasaEngine.EditorServices;
using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.EditorServices.ScreenEditor.Xaml;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.UI.MGUI;
using MGUI.Core.UI.Animation.Targets;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the options screen: its XAML and its <c>.uiscreen</c> envelope, with the engine's own serializers. The four rows
/// are buttons the player moves between; left and right change the value of a row. The first two rows are settings of the
/// player (<see cref="PlayerSettingsWriter"/>), the last two are choices only this screen knows. Every duration is in seconds (<see cref="OptionsScreenMotion"/>).
/// </summary>
public static class OptionsScreenUiWriter
{
    public const string ScreenName = "Options";
    public const string OpenCommandName = "Open";
    public const string LeaveCommandName = "Leave";
    public const string BackgroundElement = "background";
    public const string TitleElement = "title";
    public const string ValuesElement = "values";

    private const string XamlFileName = "options.xaml";
    public static readonly string ScreenRelativePath = Path.Combine(TitleScreenUiWriter.ScreensDirectory, "options.uiscreen");
    public static readonly string XamlRelativePath = Path.Combine(TitleScreenUiWriter.ScreensDirectory, XamlFileName);

    /// <summary>The rows from top to bottom: the element, its label and its values.</summary>
    public static readonly IReadOnlyList<(string Element, string Label, IReadOnlyList<string> Values)> Rows = new (string, string, IReadOnlyList<string>)[]
    {
        ("rowMusic", "music", PlayerSettingsWriter.AudioOutputs),
        ("rowDifficulty", "difficulty", PlayerSettingsWriter.Difficulties),
        ("rowButtons", "buttons", new[] { "player1", "player2" }),
        ("rowSaveLoad", "save-load", new[] { "save", "load" }),
    };

    /// <summary>The label at its normal colour, shown over the dimmed one while its row has the focus.</summary>
    public static string MarkerElement(string rowElement) => rowElement + "Focus";

    /// <summary>The box of a value, always shown.</summary>
    public static string ValueElement(string value) => value + "Value";

    /// <summary>The text of a value, shown over its box while the value is chosen.</summary>
    public static string ChoiceElement(string value) => value + "Choice";

    /// <param name="cancelTarget">The screen the player goes back to.</param>
    public static void Write(OptionsScreenSource source, string cancelTarget)
    {
        ArgumentNullException.ThrowIfNull(source);

        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenUiWriter.ScreensDirectory));
        File.WriteAllText(Path.Combine(EngineEnvironment.ProjectPath, XamlRelativePath),
            new UIScreenXamlSerializer().Serialize(BuildDocument(source)));

        UIScreenAsset screen = BuildScreen(source, cancelTarget);
        EditorAssetWriterService.SaveAsset(ScreenRelativePath, screen);
        EditorAssetCatalogService.Add(screen.Id, ScreenName, ScreenRelativePath);
    }

    private static UIScreenDocument BuildDocument(OptionsScreenSource source)
    {
        OptionsScreenMotion motion = source.Motion;
        UIScreenNode window = TitleScreenUiWriter.Window(source.ScreenSize);
        var panel = new UIScreenNode("OverlayPanel");
        window.AddChild(panel);

        // From back to front. The game draws the first sprites of its table on top: the title and the labels, then the text of
        // the chosen values, then their boxes. So the values come out from under the labels.
        UIScreenNode back = TitleScreenUiWriter.Canvas("backgroundLayer");
        UIScreenNode background = Image(source.Sprite("options-background"));
        background.Name = BackgroundElement;
        background.SetProperty("Opacity", "0");
        back.AddChild(background);
        // The band and the logo belong to the mode menu below: they neither come nor go with this screen.
        back.AddChild(Image(source.Sprite("menu-band")));
        panel.AddChild(back);

        UIScreenNode values = TitleScreenUiWriter.Canvas(ValuesElement);
        SetTransform(values, $"Translation=\"{Text(-motion.SlideInDistance)},0\"");
        panel.AddChild(values);
        foreach (string value in Rows.SelectMany(row => row.Values))
            values.AddChild(ValueImage(ValueElement(value), source.Sprite("options-value-" + value)));
        foreach (string value in Rows.SelectMany(row => row.Values))
            values.AddChild(ValueImage(ChoiceElement(value), source.Sprite("options-choice-" + value)));

        UIScreenNode front = TitleScreenUiWriter.Canvas("labels");
        panel.AddChild(front);
        for (int row = 0; row < Rows.Count; row++)
            front.AddChild(RowButton(Rows[row].Element, source.Sprite("options-label-" + Rows[row].Label), source, motion.RiseStart[row + 1]));

        UIScreenNode title = Image(source.Sprite("options-title"));
        title.Name = TitleElement;
        SetTransform(title, RiseTransform(motion, motion.RiseStart[0]));
        front.AddChild(title);

        front.AddChild(Image(source.Sprite("menu-logo")));

        foreach (UIScreenNode layer in OptionsMessages.BuildBusyLayers(source))
            panel.AddChild(layer);

        var document = new UIScreenDocument();
        document.SetRoot(window);
        return document;
    }

    private static UIScreenNode RowButton(string name, OptionsSprite label, OptionsScreenSource source, float riseStart)
    {
        UIScreenNode button = ImageButton(name, label);
        SetTransform(button, RiseTransform(source.Motion, riseStart));

        var images = new UIScreenNode("OverlayPanel");
        button.AddChild(images);
        UIScreenNode dimmed = PlainImage(label);
        dimmed.SetProperty("TextureColor", Gray(source.DimmedLabelLevel));
        images.AddChild(dimmed);
        UIScreenNode marker = PlainImage(label);
        marker.Name = MarkerElement(name);
        images.AddChild(marker);
        return button;
    }

    /// <summary>An empty button at the place of a sprite. Only what is put in it shows: it has no border, no margin inside and
    /// no colour of its own.</summary>
    internal static UIScreenNode ImageButton(string name, OptionsSprite sprite)
    {
        var button = new UIScreenNode("Button") { Name = name };
        button.SetProperty("Width", Text(sprite.Source.Width));
        button.SetProperty("Height", Text(sprite.Source.Height));
        button.SetProperty("CanvasLeft", Text(sprite.Position.X));
        button.SetProperty("CanvasTop", Text(sprite.Position.Y));
        button.SetProperty("Padding", "0");
        button.SetProperty("BorderThickness", "0");
        button.SetProperty("Background", "Transparent");
        button.SetProperty("SelectedBackground", "Transparent");
        button.SetProperty("BackgroundFocusedColor", "Transparent");
        return button;
    }

    private static UIScreenNode ValueImage(string name, OptionsSprite sprite)
    {
        UIScreenNode image = Image(sprite);
        image.Name = name;
        image.SetProperty("Opacity", "0");
        return image;
    }

    internal static UIScreenNode Image(OptionsSprite sprite)
    {
        UIScreenNode image = PlainImage(sprite);
        image.SetProperty("CanvasLeft", Text(sprite.Position.X));
        image.SetProperty("CanvasTop", Text(sprite.Position.Y));
        return image;
    }

    internal static UIScreenNode PlainImage(OptionsSprite sprite)
    {
        var image = new UIScreenNode("Image");
        image.SetProperty("SourceName", sprite.Name);
        image.SetProperty("Stretch", "Fill");
        image.SetProperty("Width", Text(sprite.Source.Width));
        image.SetProperty("Height", Text(sprite.Source.Height));
        return image;
    }

    // The game scales a sprite around its point (mx, my), the middle of the title and of the labels.
    private static string RiseTransform(OptionsScreenMotion motion, float offset)
        => $"Translation=\"0,{Text(offset)}\" Scale=\"{Text(motion.RiseStartScale)},1\" Origin=\"0.5,0.5\"";

    internal static void SetTransform(UIScreenNode node, string attributes)
        => node.SetProperty("RenderTransform", $"<RenderTransform {attributes} />", "xaml");

    private static UIScreenAsset BuildScreen(OptionsScreenSource source, string cancelTarget)
    {
        var screen = new UIScreenAsset
        {
            Name = ScreenName,
            SourceXamlFile = XamlFileName,
            PreviewResolution = source.ScreenSize,
            IsModal = true,
            FillView = true,
            DefaultFocus = Rows[0].Element,
            FocusWrap = UIScreenFocusWrap.Vertical,
            NavigationDirections = UIScreenNavigationDirections.Vertical,
            OnOpenCommand = OpenCommandName,
            CancelCommand = LeaveCommandName,
            RemembersState = true,
        };
        foreach ((string element, _, _) in Rows)
            screen.FocusMarkers.Add(new UIScreenFocusMarkerData { Element = element, Marker = MarkerElement(element) });

        screen.Selectors.Add(Selector(Rows[0], setting: PlayerSettingsWriter.AudioOutput));
        screen.Selectors.Add(Selector(Rows[1], setting: PlayerSettingsWriter.Difficulty));
        screen.Selectors.Add(Selector(Rows[2], state: "player"));
        screen.Selectors.Add(Selector(Rows[3], state: "file"));

        // As in the game, the buttons of the second player need the second gamepad.
        screen.Selectors[2].Options[1].RequiredGamePad = 2;
        for (int player = 0; player < 2; player++)
        {
            string command = "OpenButtons" + (player + 1);
            screen.Selectors[2].Options[player].Command = command;
            var open = new UIScreenCommandData { Name = command };
            open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.OpenScreen, Target = ButtonScreenUiWriter.ScreenName(player) });
            screen.UICommands.Add(open);
        }

        screen.Selectors[3].Options[0].Command = OptionsMessages.SaveCommandName;
        screen.Selectors[3].Options[1].Command = OptionsMessages.LoadCommandName;

        screen.UICommands.Add(BuildOpen(source));
        screen.UICommands.Add(BuildLeave(source, cancelTarget));
        OptionsMessages.AddCommands(screen);
        return screen;
    }

    private static UIScreenSelectorData Selector(
        (string Element, string Label, IReadOnlyList<string> Values) row, string setting = "", string state = "")
    {
        var selector = new UIScreenSelectorData { Element = row.Element, Setting = setting, State = state };
        foreach (string value in row.Values)
            selector.Options.Add(new UIScreenSelectorOptionData { Value = value, Marker = ChoiceElement(value) });
        return selector;
    }

    private static UIScreenCommandData BuildOpen(OptionsScreenSource source)
    {
        OptionsScreenMotion motion = source.Motion;
        float rise = OptionsScreenMotion.Seconds(motion.RiseFrames);
        float entrance = OptionsScreenMotion.Seconds(motion.EntranceFrames);
        var open = new UIScreenCommandData { Name = OpenCommandName };

        // The title screen leaves its black veil over the UI. The background brings the light here.
        open.Actions.Add(TitleScreenUiWriter.Fade(Color.Transparent, Color.Transparent, 0));
        open.Actions.Add(Animate(BackgroundElement, UIBuiltInAnimationTargets.Paths.Opacity, Value(0), Value(1), 0, entrance));
        foreach ((string element, int index) in FrontElements())
        {
            open.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.RenderTransformTranslation,
                Value(0, motion.RiseStart[index]), Value(0, 0), 0, rise));
            open.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.RenderTransformScale,
                Value(motion.RiseStartScale, 1), Value(1, 1), 0, rise));
        }

        open.Actions.Add(Animate(ValuesElement, UIBuiltInAnimationTargets.Paths.RenderTransformTranslation,
            Value(-motion.SlideInDistance, 0), Value(0, 0), rise, entrance - rise));
        foreach ((string element, int x) in ValueElements(source))
        {
            open.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.Opacity,
                null, Value(1), OptionsScreenMotion.Seconds(motion.ShowFrame(x)), 0));
        }

        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        return open;
    }

    private static UIScreenCommandData BuildLeave(OptionsScreenSource source, string cancelTarget)
    {
        OptionsScreenMotion motion = source.Motion;
        float slide = OptionsScreenMotion.Seconds(motion.SlideOutFrames);
        float exit = OptionsScreenMotion.Seconds(motion.ExitFrames);
        var leave = new UIScreenCommandData { Name = LeaveCommandName };

        leave.Actions.Add(Animate(BackgroundElement, UIBuiltInAnimationTargets.Paths.Opacity, Value(1), Value(0), 0, exit));
        leave.Actions.Add(Animate(ValuesElement, UIBuiltInAnimationTargets.Paths.RenderTransformTranslation,
            Value(0, 0), Value(-motion.SlideOutDistance, 0), 0, slide));
        foreach ((string element, int x) in ValueElements(source))
        {
            leave.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.Opacity,
                null, Value(0), OptionsScreenMotion.Seconds(motion.HideFrame(x)), 0));
        }

        // An animation writes nothing before its delay ends, then takes its first value: that is the jump of the last two rows.
        foreach ((string element, int index) in FrontElements())
        {
            leave.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.RenderTransformTranslation,
                Value(0, motion.ExitStart[index]), Value(0, motion.ExitEnd[index]), slide, exit - slide));
            leave.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.RenderTransformScale,
                Value(1, 1), Value(motion.ExitEndScale, 1), slide, exit - slide));
        }

        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.OpenScreen, Target = cancelTarget });
        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.CloseScreen });
        return leave;
    }

    private static IEnumerable<(string Element, int Index)> FrontElements()
        => Rows.Select(row => row.Element).Prepend(TitleElement).Select((element, index) => (element, index));

    // With their x from the centre of the screen, as the game counts it.
    private static IEnumerable<(string Element, int X)> ValueElements(OptionsScreenSource source)
        => Rows.SelectMany(row => row.Values).SelectMany(value => new[]
        {
            (ValueElement(value), source.Sprite("options-value-" + value).Position.X - source.ScreenSize.X / 2),
            (ChoiceElement(value), source.Sprite("options-choice-" + value).Position.X - source.ScreenSize.X / 2),
        });

    internal static UIScreenActionData Animate(
        string element, string property, UIScreenAnimationValue? from, UIScreenAnimationValue to, float delay, float duration) => new()
    {
        Type = UIScreenActionType.Animate,
        Target = element,
        Property = property,
        AnimationFrom = from,
        AnimationTo = to,
        DelaySeconds = delay,
        DurationSeconds = duration,
    };

    internal static UIScreenAnimationValue Value(float value) => new(value);

    internal static UIScreenAnimationValue Value(float x, float y) => new(new[] { x, y });

    internal static string Gray(int level) => $"#{level:X2}{level:X2}{level:X2}";

    internal static string Text(float value) => value.ToString(CultureInfo.InvariantCulture);
}
