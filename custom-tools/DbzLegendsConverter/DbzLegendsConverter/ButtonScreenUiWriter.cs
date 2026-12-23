using System.Xml.Linq;
using CasaEngine.EditorServices;
using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.EditorServices.ScreenEditor.Xaml;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.UI.MGUI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using Paths = MGUI.Core.UI.Animation.Targets.UIBuiltInAnimationTargets.Paths;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the two button screens, one a player: a screen takes no parameter. Each shows the 11 buttons of
/// FUN_80028B38 @ 0x80028B38 and what they do, and a twelfth row, which the game does not have, that puts the buttons of the
/// player back. The rows are the <c>input_binding_rows</c> of the engine, on the settings of <see cref="PlayerSettingsWriter"/>.
/// </summary>
/// <remarks>
/// A button screen is modal, over the options screen, which stays as it is below. So it has its own copy of the title and of
/// the labels, at the same place, to move them away and back as the game does; the values of the options go under its
/// background, which fades in, instead of sliding out.
/// </remarks>
public static class ButtonScreenUiWriter
{
    public const string BackgroundElement = "background";
    public const string TitleElement = "title";
    public const string HeaderElement = "header";
    public const string RowsElement = "rows";
    public const string LinesElement = "lines";
    public const string GamepadElement = "gamepad";
    public const string PlayerElement = "player";
    public const string ResetElement = "rowDefaults";

    private const string ResetCommandName = "Reset";
    private const string TurnBackAnimation = "gamepadTurnsBack";
    private const string BindingPrefix = "dataBinding";
    private const string BindingNamespace = "clr-namespace:MGUI.Core.UI.DataBinding;assembly=MGUI.Core";
    private static readonly string[] OtherLabels = { "music", "difficulty", "save-load" };

    // Their places among the four labels of the options.
    private static readonly int[] OtherLabelRows = { 0, 1, 3 };

    /// <param name="player">0 or 1.</param>
    public static string ScreenName(int player) => $"ButtonConfig{player + 1}P";

    public static string RowElement(Buttons button) => "row" + button;

    /// <summary>The image of the action of a row, half dimmed.</summary>
    public static string ImageElement(Buttons button) => "image" + button;

    /// <summary>What moves when the row changes its action.</summary>
    public static string SlideElement(Buttons button) => "slide" + button;

    /// <summary>The same image at its normal colour, while the row has the focus.</summary>
    public static string LitElement(string rowElement) => rowElement + "Lit";

    /// <summary>The same image at its normal colour, while the row changes its action.</summary>
    public static string MovingElement(Buttons button) => "moving" + button;

    /// <summary>The line from a row to its button on the gamepad, while the row has the focus.</summary>
    public static string LineElement(Buttons button) => "line" + button;

    /// <summary>The line and the image of a taken row.</summary>
    public static string HeldElement(Buttons button) => "held" + button;

    private static string LabelElement(string label) => "label-" + label;

    public static void Write(OptionsScreenSource source, BootExeConstants defaults)
    {
        ArgumentNullException.ThrowIfNull(source);

        IReadOnlyList<(Buttons Button, string Action)> rows = GameInputWriter.ReadRows(source.Constants, defaults);
        var motion = new ButtonScreenMotion(source.Constants);
        for (int player = 0; player < PlayerSettingsWriter.PlayerButtons.Count; player++)
        {
            string file = $"button_config_{player + 1}p";
            File.WriteAllText(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenUiWriter.ScreensDirectory, file + ".xaml"),
                WithBindings(new UIScreenXamlSerializer().Serialize(BuildDocument(source, motion, rows, player))));

            UIScreenAsset screen = BuildScreen(source, motion, rows, player, file + ".xaml");
            string relativePath = Path.Combine(TitleScreenUiWriter.ScreensDirectory, file + ".uiscreen");
            EditorAssetWriterService.SaveAsset(relativePath, screen);
            EditorAssetCatalogService.Add(screen.Id, screen.Name, relativePath);
        }
    }

    // The serializer of a new document declares no namespace but its own, and a binding needs one.
    private static string WithBindings(string xaml)
    {
        XElement window = XElement.Parse(xaml);
        window.SetAttributeValue(XNamespace.Xmlns + BindingPrefix, BindingNamespace);
        return window.ToString();
    }

    private static UIScreenDocument BuildDocument(
        OptionsScreenSource source, ButtonScreenMotion motion, IReadOnlyList<(Buttons Button, string Action)> rows, int player)
    {
        UIScreenNode window = TitleScreenUiWriter.Window(source.ScreenSize);
        window.SetProperty("Background", "Transparent");
        var panel = new UIScreenNode("OverlayPanel");
        window.AddChild(panel);

        // From back to front, as in the options screen: the gamepad and the rows are under the title, the labels and the logo.
        UIScreenNode back = AddLayer(panel, "back");
        back.AddChild(Named(OptionsScreenUiWriter.Image(source.Sprite("options-background")), BackgroundElement, isHidden: true));
        back.AddChild(OptionsScreenUiWriter.Image(source.Sprite("menu-band")));

        // The console stretches the texels of the sprite, one less each way, over its whole size.
        int padWidth = source.Constants.Get("gamepad.width");
        int padHeight = source.Constants.Get("gamepad.height");
        UIScreenNode gamepad = Named(OptionsScreenUiWriter.Image(source.Sprite("buttons-gamepad")), GamepadElement, isHidden: false);
        gamepad.SetProperty("Width", OptionsScreenUiWriter.Text(padWidth));
        gamepad.SetProperty("Height", OptionsScreenUiWriter.Text(padHeight));
        string padOrigin = $"{Ratio(source.Constants.Get("gamepad.pivotX"), padWidth)},{Ratio(source.Constants.Get("gamepad.pivotY"), padHeight)}";
        string scale = OptionsScreenUiWriter.Text(motion.GamepadScaleStart);
        OptionsScreenUiWriter.SetTransform(gamepad, $"Scale=\"{scale},{scale}\" Origin=\"{padOrigin}\"");
        back.AddChild(gamepad);
        back.AddChild(Named(OptionsScreenUiWriter.Image(source.Sprite($"buttons-player{player + 1}")), PlayerElement, isHidden: true));

        // The rows open around one point: the right end of the images, 8 pixels under the middle of the screen.
        UIScreenNode images = AddLayer(panel, RowsElement);
        Point size = source.ScreenSize;
        string origin = $"{Ratio(size.X / 2 + source.Constants.Get("buttonRow.x"), size.X)},"
            + Ratio(size.Y / 2 + (int)source.Constants.GetDouble("buttonRow.offsetY", isWhole: true), size.Y);
        OptionsScreenUiWriter.SetTransform(images, $"Scale=\"0,0\" Origin=\"{origin}\"");

        UIScreenNode front = AddLayer(panel, "front");
        for (int i = 0; i < OtherLabels.Length; i++)
            front.AddChild(MovingLabel(source.Sprite("options-label-" + OtherLabels[i]), LabelElement(OtherLabels[i]), source.DimmedLabelLevel));
        front.AddChild(MovingLabel(source.Sprite("options-label-buttons"), HeaderElement, level: null));
        front.AddChild(MovingLabel(source.Sprite("options-title"), TitleElement, level: null));
        front.AddChild(OptionsScreenUiWriter.Image(source.Sprite("menu-logo")));

        UIScreenNode lines = AddLayer(panel, LinesElement);
        lines.SetProperty("Opacity", "0");
        lines.SetProperty("IsHitTestVisible", "False");
        UIScreenNode buttons = AddLayer(panel, "buttons");

        for (int row = 0; row < rows.Count; row++)
        {
            (Buttons button, string action) = rows[row];
            OptionsSprite sprite = RowSprite(source, action, row);
            UIScreenNode slide = AddLayer(images, SlideElement(button));
            slide.AddChild(Named(Dimmed(OptionsScreenUiWriter.Image(sprite), source.DimmedLabelLevel), ImageElement(button), isHidden: false));
            slide.AddChild(Named(SameImage(sprite, button), MovingElement(button), isHidden: true));
            slide.AddChild(Named(SameImage(sprite, button), LitElement(RowElement(button)), isHidden: false));

            lines.AddChild(Named(Line(source, row, isTaken: false), LineElement(button), isHidden: false));
            UIScreenNode held = AddLayer(lines, HeldElement(button));
            held.AddChild(SameImage(sprite, button));
            held.AddChild(Line(source, row, isTaken: true));
            buttons.AddChild(OptionsScreenUiWriter.ImageButton(RowElement(button), sprite));
        }

        OptionsSprite defaultsLabel = source.Sprite("buttons-defaults");
        images.AddChild(Dimmed(OptionsScreenUiWriter.Image(defaultsLabel), source.DimmedLabelLevel));
        images.AddChild(Named(OptionsScreenUiWriter.Image(defaultsLabel), LitElement(ResetElement), isHidden: false));
        UIScreenNode reset = OptionsScreenUiWriter.ImageButton(ResetElement, defaultsLabel);
        reset.SetProperty("CommandName", ResetCommandName);
        buttons.AddChild(reset);

        var document = new UIScreenDocument();
        document.SetRoot(window);
        return document;
    }

    private static UIScreenAsset BuildScreen(OptionsScreenSource source, ButtonScreenMotion motion,
        IReadOnlyList<(Buttons Button, string Action)> rows, int player, string xamlFile)
    {
        var screen = new UIScreenAsset
        {
            Name = ScreenName(player),
            SourceXamlFile = xamlFile,
            PreviewResolution = source.ScreenSize,
            IsModal = true,
            FillView = true,
            DefaultFocus = RowElement(rows[0].Button),
            FocusWrap = UIScreenFocusWrap.Vertical,
            NavigationDirections = UIScreenNavigationDirections.Vertical,
            OnOpenCommand = OptionsScreenUiWriter.OpenCommandName,
            CancelCommand = OptionsScreenUiWriter.LeaveCommandName,
            InputBindingRows = new UIScreenInputBindingRowsData { Setting = PlayerSettingsWriter.PlayerButtons[player] },
        };

        foreach (string action in OptionsScreenSource.ActionNames)
            screen.InputBindingRows.ActionImages.Add(new UIScreenActionImageData { Action = action, Image = "button-action-" + action });

        foreach ((Buttons button, _) in rows)
        {
            string element = RowElement(button);
            screen.FocusMarkers.Add(new UIScreenFocusMarkerData { Element = element, Marker = LitElement(element) });
            screen.FocusMarkers.Add(new UIScreenFocusMarkerData { Element = element, Marker = LineElement(button) });
            screen.InputBindingRows.Rows.Add(new UIScreenInputBindingRowData
            {
                Element = element,
                Button = button.ToString(),
                Image = ImageElement(button),
                HeldMarker = HeldElement(button),
                LeaveAnimation = "leave" + button,
                EnterAnimation = "enter" + button,
            });
            screen.UIAnimations.Add(Slide("leave" + button, button, motion, from: 0, to: -motion.SwapDistance, movingAtEnd: 1));
            screen.UIAnimations.Add(Slide("enter" + button, button, motion, from: -motion.SwapDistance, to: 0, movingAtEnd: 0));
        }

        screen.FocusMarkers.Add(new UIScreenFocusMarkerData { Element = ResetElement, Marker = LitElement(ResetElement) });

        screen.UIAnimations.Add(TurnBack(motion));
        var reset = new UIScreenCommandData { Name = ResetCommandName };
        reset.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.ResetSetting, Target = PlayerSettingsWriter.PlayerButtons[player] });
        screen.UICommands.Add(reset);
        screen.UICommands.Add(BuildOpen(source, motion));
        screen.UICommands.Add(BuildLeave(source, motion));
        return screen;
    }

    private static UIScreenCommandData BuildOpen(OptionsScreenSource source, ButtonScreenMotion motion)
    {
        var open = new UIScreenCommandData { Name = OptionsScreenUiWriter.OpenCommandName };
        void Add(string element, string property, UIScreenAnimationValue? from, UIScreenAnimationValue to, float start, float frames)
            => open.Actions.Add(Animate(element, property, from, to, start, frames));

        Add(BackgroundElement, Paths.Opacity, Value(0), Value(1), 0, motion.HideFrames);
        Add(GamepadElement, Paths.RenderTransformScale, Value(motion.GamepadScaleStart, motion.GamepadScaleStart), Value(motion.GamepadScale, motion.GamepadScale), 0, motion.GrowFrames);
        Add(GamepadElement, Paths.RenderTransformRotation, Value(0), Value(360), 1, motion.TurnFrames);
        Add(HeaderElement, Paths.RenderTransformTranslation, Value(0, 0), Value(0, -motion.HeaderDistance), motion.HideFrames, motion.HeaderFrames);
        Add(RowsElement, Paths.RenderTransformScale, Value(0, 0), Value(1, 1), motion.EntranceMoveStart, motion.MoveFrames);
        foreach ((string element, float distance) in LeavingLabels(source, motion))
        {
            Add(element, Paths.RenderTransformTranslation, Value(0, 0), Value(0, distance), motion.EntranceMoveStart, motion.MoveFrames);
            Add(element, Paths.RenderTransformScale, Value(1, 1), Value(motion.LabelScale, 1), motion.EntranceMoveStart, motion.MoveFrames);
        }

        Add(PlayerElement, Paths.Opacity, null, Value(1), motion.EntranceFrames + 1, 0);
        Add(LinesElement, Paths.Opacity, null, Value(1), motion.EntranceFrames + 2, 0);
        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        return open;
    }

    private static UIScreenCommandData BuildLeave(OptionsScreenSource source, ButtonScreenMotion motion)
    {
        var leave = new UIScreenCommandData { Name = OptionsScreenUiWriter.LeaveCommandName };
        void Add(string element, string property, UIScreenAnimationValue? from, UIScreenAnimationValue to, float start, float frames)
            => leave.Actions.Add(Animate(element, property, from, to, start, frames));

        Add(PlayerElement, Paths.Opacity, null, Value(0), 0, 0);
        Add(LinesElement, Paths.Opacity, null, Value(0), 0, 0);
        Add(HeaderElement, Paths.RenderTransformTranslation, Value(0, -motion.HeaderDistance), Value(0, 0), 0, motion.HeaderFrames);
        Add(RowsElement, Paths.RenderTransformScale, Value(1, 1), Value(0, 0), motion.ExitMoveStart, motion.MoveFrames);
        foreach ((string element, float distance) in LeavingLabels(source, motion))
        {
            Add(element, Paths.RenderTransformTranslation, Value(0, distance), Value(0, 0), motion.ExitMoveStart, motion.MoveFrames);
            Add(element, Paths.RenderTransformScale, Value(motion.LabelScale, 1), Value(1, 1), motion.ExitMoveStart, motion.MoveFrames);
        }

        Add(GamepadElement, Paths.RenderTransformScale, Value(motion.GamepadScale, motion.GamepadScale), Value(motion.GamepadScaleEnd, motion.GamepadScaleEnd), 0, motion.ExitFrames);
        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.PlayAnimation, Target = TurnBackAnimation });
        Add(BackgroundElement, Paths.Opacity, Value(1), Value(0), motion.ExitMoveEnd, motion.HideFrames);
        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.CloseScreen });
        return leave;
    }

    /// <summary>The title and the three labels that leave the screen, and how far each goes, down or up.</summary>
    private static IEnumerable<(string Element, float Distance)> LeavingLabels(OptionsScreenSource source, ButtonScreenMotion motion)
        => OtherLabels.Select((label, i) => (LabelElement(label), (float)(motion.LabelEnd - source.Constants.LabelY[OtherLabelRows[i]])))
            .Prepend((TitleElement, motion.TitleEnd - source.Constants.TitleY));

    /// <summary>The turn of the exit has two speeds, and a property has one animation at a time.</summary>
    private static UIScreenAnimationData TurnBack(ButtonScreenMotion motion)
    {
        float frames = motion.ExitMoveEnd + motion.HideFrames;
        return new UIScreenAnimationData
        {
            Name = TurnBackAnimation,
            Animation = new JObject
            {
                ["version"] = 1,
                ["root"] = new JObject
                {
                    ["kind"] = "KeyFrames", ["element"] = GamepadElement, ["path"] = Paths.RenderTransformRotation, ["valueType"] = "Single",
                    ["duration"] = Duration(frames),
                    ["track"] = new JArray
                    {
                        Key(0, 360), Key(motion.ExitMoveStart / frames, 360), Key(motion.ExitMoveEnd / frames, motion.ExitTurnMiddle), Key(1, 0),
                    },
                },
            },
        };
    }

    private static string Duration(float frames) => TimeSpan.FromSeconds(OptionsScreenMotion.Seconds(frames)).ToString("c");

    private static JObject Key(double offset, float value) => new() { ["offset"] = offset, ["value"] = OptionsScreenUiWriter.Text(value) };

    /// <summary>One half of an exchange. The image moves at its normal colour, then takes that of its row again.</summary>
    private static UIScreenAnimationData Slide(string name, Buttons button, ButtonScreenMotion motion, int from, int to, int movingAtEnd)
    {
        string duration = Duration(motion.SwapFrames);
        return new UIScreenAnimationData
        {
            Name = name,
            Animation = new JObject
            {
                ["version"] = 1,
                ["root"] = new JObject
                {
                    ["kind"] = "Storyboard",
                    ["element"] = SlideElement(button),
                    ["children"] = new JArray
                    {
                        new JObject
                        {
                            ["kind"] = "Property", ["path"] = Paths.RenderTransformTranslation, ["valueType"] = "Vector2",
                            ["duration"] = duration, ["from"] = $"{from},0", ["to"] = $"{to},0",
                        },
                        new JObject
                        {
                            ["kind"] = "KeyFrames", ["element"] = MovingElement(button), ["path"] = Paths.Opacity, ["valueType"] = "Single",
                            ["duration"] = duration, ["track"] = new JArray { Key(0, 1), Key(0.999, 1), Key(1, movingAtEnd) },
                        },
                    },
                },
            },
        };
    }

    private static OptionsSprite RowSprite(OptionsScreenSource source, string action, int row)
    {
        OptionsSprite sprite = source.Sprite("button-action-" + action);
        return sprite with { Position = new(sprite.Position.X, sprite.Position.Y + source.Constants.ButtonRowY(row) - source.Constants.ButtonRowY(0)) };
    }

    // The engine changes the image of the row; the copies follow it.
    private static UIScreenNode SameImage(OptionsSprite sprite, Buttons button)
    {
        UIScreenNode image = OptionsScreenUiWriter.Image(sprite);
        image.SetProperty("SourceName", $"{{{BindingPrefix}:MGBinding ElementName={ImageElement(button)}, Path=SourceName, Mode=OneWay}}");
        return image;
    }

    // Under the image, from the edge of the screen to its end, then to the button on the gamepad.
    private static UIScreenNode Line(OptionsScreenSource source, int row, bool isTaken)
    {
        SelectExeConstants constants = source.Constants;
        int centerX = source.ScreenSize.X / 2;
        int centerY = source.ScreenSize.Y / 2;
        int left = centerX + constants.Get("leader.startX");
        int y = centerY + constants.Get("leader.firstY") + row * constants.Get("buttonRow.spacing");
        int endX = centerX + constants.LeaderEnds[row].Item1;
        int endY = centerY + constants.LeaderEnds[row].Item2;
        int top = Math.Min(y, endY);
        int bright = constants.Get("line.bright");
        int dark = constants.Get("line.dark");

        var line = new UIScreenNode("Polyline");
        // A Polyline draws its points from the corner of their bounds.
        line.SetProperty("CanvasLeft", OptionsScreenUiWriter.Text(left));
        line.SetProperty("CanvasTop", OptionsScreenUiWriter.Text(top));
        line.SetProperty("Points", $"0,{y - top} {centerX + constants.Get("leader.elbowX") - left},{y - top} {endX - left},{endY - top}");
        line.SetProperty("Stroke", isTaken ? $"#{bright:X2}{bright:X2}{dark:X2}" : $"#{dark:X2}{dark:X2}{bright:X2}");
        line.SetProperty("StrokeThickness", "1");
        return line;
    }

    private static UIScreenNode MovingLabel(OptionsSprite sprite, string name, int? level)
    {
        UIScreenNode image = Named(OptionsScreenUiWriter.Image(sprite), name, isHidden: false);
        OptionsScreenUiWriter.SetTransform(image, "Origin=\"0.5,0.5\"");
        return level == null ? image : Dimmed(image, level.Value);
    }

    private static UIScreenNode Dimmed(UIScreenNode image, int level)
    {
        image.SetProperty("TextureColor", OptionsScreenUiWriter.Gray(level));
        return image;
    }

    private static UIScreenNode Named(UIScreenNode node, string name, bool isHidden)
    {
        node.Name = name;
        if (isHidden)
            node.SetProperty("Opacity", "0");
        return node;
    }

    private static UIScreenNode AddLayer(UIScreenNode parent, string name)
    {
        UIScreenNode layer = TitleScreenUiWriter.Canvas(name);
        parent.AddChild(layer);
        return layer;
    }

    private static UIScreenActionData Animate(
        string element, string property, UIScreenAnimationValue? from, UIScreenAnimationValue to, float start, float frames)
        => OptionsScreenUiWriter.Animate(element, property, from, to, OptionsScreenMotion.Seconds(start), OptionsScreenMotion.Seconds(frames));

    private static UIScreenAnimationValue Value(float value) => OptionsScreenUiWriter.Value(value);

    private static UIScreenAnimationValue Value(float x, float y) => OptionsScreenUiWriter.Value(x, y);

    private static string Ratio(int part, int whole) => OptionsScreenUiWriter.Text(part / (float)whole);
}
