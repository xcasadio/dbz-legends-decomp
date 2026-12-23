using CasaEngine.EditorServices;
using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.EditorServices.ScreenEditor.Xaml;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.UI.MGUI;
using MGUI.Core.UI.Animation.Targets;

namespace DbzLegendsConverter;

/// <summary>
/// The messages of the row 設定, white on the darkened screen as in ShowCardMessage @ 0x80027A58. セーブ中 and ロード中 are
/// layers of the options screen, shown for a time. The three failures are modal screens the player closes with Cancel.
/// </summary>
public static class OptionsMessages
{
    public const string SaveCommandName = "Save";
    public const string LoadCommandName = "Load";
    public const string SavingElement = "saving";
    public const string LoadingElement = "loading";
    public const string CloseCommandName = "Close";

    public const string NoFileScreen = "OptionsNoFile";
    public const string SaveFailedScreen = "OptionsSaveFailed";
    public const string LoadFailedScreen = "OptionsLoadFailed";

    /// <summary>How long セーブ中 and ロード中 stay, in seconds (author decision Q7).</summary>
    public const float SavingSeconds = 0.5f;
    public const float LoadingSeconds = 0.25f;

    private const string CancelElement = "cancel";

    private static readonly (string Screen, string File, string[] Sprites)[] Failures =
    {
        (NoFileScreen, "options-no-file", new[] { "message-no-file-1", "message-no-file-2" }),
        (SaveFailedScreen, "options-save-failed", new[] { "message-failed-save", "message-failed-1", "message-failed-2" }),
        (LoadFailedScreen, "options-load-failed", new[] { "message-failed-load", "message-failed-1", "message-failed-2" }),
    };

    /// <summary>The layers to put over the options screen. They take no click: they are there, unseen, all the time.</summary>
    internal static IEnumerable<UIScreenNode> BuildBusyLayers(OptionsScreenSource source)
    {
        foreach ((string name, string sprite) in new[] { (SavingElement, "message-saving"), (LoadingElement, "message-loading") })
        {
            UIScreenNode layer = TitleScreenUiWriter.Canvas(name);
            layer.SetProperty("Opacity", "0");
            layer.SetProperty("IsHitTestVisible", "False");
            layer.AddChild(Veil(source));
            layer.AddChild(OptionsScreenUiWriter.Image(source.Sprite(sprite)));
            yield return layer;
        }
    }

    internal static void AddCommands(UIScreenAsset screen)
    {
        AddFileCommand(screen, SaveCommandName, UIScreenActionType.SaveSettings, SavingElement, SavingSeconds, SaveFailedScreen);
        UIScreenActionData load = AddFileCommand(
            screen, LoadCommandName, UIScreenActionType.ReloadSettings, LoadingElement, LoadingSeconds, LoadFailedScreen);
        load.NotFoundCommand = AddResult(screen, LoadCommandName + "NotFound", LoadingElement, NoFileScreen);
    }

    /// <summary>Writes the three screens of the failures.</summary>
    public static void WriteScreens(OptionsScreenSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        foreach ((string name, string file, string[] sprites) in Failures)
        {
            UIScreenNode window = TitleScreenUiWriter.Window(source.ScreenSize);
            window.SetProperty("Background", "Transparent");
            UIScreenNode layer = TitleScreenUiWriter.Canvas("message");
            window.AddChild(layer);
            layer.AddChild(Veil(source));
            foreach (string sprite in sprites)
                layer.AddChild(OptionsScreenUiWriter.Image(source.Sprite(sprite)));

            // 中止=×ボタン. It takes the focus, so that no key reaches the rows below, and confirming it does nothing.
            OptionsSprite cancel = source.Sprite("message-cancel");
            UIScreenNode button = OptionsScreenUiWriter.ImageButton(CancelElement, cancel);
            button.AddChild(OptionsScreenUiWriter.PlainImage(cancel));
            layer.AddChild(button);

            var document = new UIScreenDocument();
            document.SetRoot(window);
            string xamlFile = file + ".xaml";
            File.WriteAllText(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenUiWriter.ScreensDirectory, xamlFile),
                new UIScreenXamlSerializer().Serialize(document));

            var screen = new UIScreenAsset
            {
                Name = name,
                SourceXamlFile = xamlFile,
                PreviewResolution = source.ScreenSize,
                IsModal = true,
                FillView = true,
                DefaultFocus = CancelElement,
                CancelCommand = CloseCommandName,
            };
            var close = new UIScreenCommandData { Name = CloseCommandName };
            close.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.CloseScreen });
            screen.UICommands.Add(close);

            string relativePath = Path.Combine(TitleScreenUiWriter.ScreensDirectory, file + ".uiscreen");
            EditorAssetWriterService.SaveAsset(relativePath, screen);
            EditorAssetCatalogService.Add(screen.Id, name, relativePath);
        }
    }

    // The message, then the file: the list holds the inputs meanwhile.
    private static UIScreenActionData AddFileCommand(
        UIScreenAsset screen, string name, UIScreenActionType type, string element, float seconds, string failureScreen)
    {
        var file = new UIScreenActionData
        {
            Type = type,
            SucceededCommand = AddResult(screen, name + "Succeeded", element, null),
            FailedCommand = AddResult(screen, name + "Failed", element, failureScreen),
        };
        var command = new UIScreenCommandData { Name = name };
        command.Actions.Add(Show(element, 1, seconds));
        command.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        command.Actions.Add(file);
        screen.UICommands.Add(command);
        return file;
    }

    /// <returns>The name of the command.</returns>
    private static string AddResult(UIScreenAsset screen, string name, string element, string? failureScreen)
    {
        var result = new UIScreenCommandData { Name = name };
        result.Actions.Add(Show(element, 0, 0));
        if (failureScreen != null)
            result.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.OpenScreen, Target = failureScreen });
        screen.UICommands.Add(result);
        return name;
    }

    // From and to are the same: the layer changes at once, and the time is how long it stays.
    private static UIScreenActionData Show(string element, float opacity, float seconds) => OptionsScreenUiWriter.Animate(
        element, UIBuiltInAnimationTargets.Paths.Opacity, new UIScreenAnimationValue(opacity), new UIScreenAnimationValue(opacity), 0, seconds);

    private static UIScreenNode Veil(OptionsScreenSource source)
    {
        var veil = new UIScreenNode("Border");
        veil.SetProperty("CanvasLeft", "0");
        veil.SetProperty("CanvasTop", "0");
        veil.SetProperty("Width", OptionsScreenUiWriter.Text(source.ScreenSize.X));
        veil.SetProperty("Height", OptionsScreenUiWriter.Text(source.ScreenSize.Y));
        veil.SetProperty("BorderThickness", "0");
        veil.SetProperty("Background", "Black");
        veil.SetProperty("Opacity", OptionsScreenUiWriter.Text(source.MessageVeilOpacity));
        return veil;
    }
}
