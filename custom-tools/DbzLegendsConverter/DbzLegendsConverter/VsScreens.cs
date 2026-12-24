using CasaEngine.EditorServices;
using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.EditorServices.ScreenEditor.Xaml;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.UI.MGUI;
using MGUI.Core.UI.Animation.Targets;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>What the screens of the VS mode share: their files, and their moves counted in pictures of the game.</summary>
internal static class VsScreens
{
    public const string OpenCommandName = "Open";

    /// <summary>The files of a screen, without their extension.</summary>
    public static string PathOf(string fileName, string extension) => Path.Combine(TitleScreenUiWriter.ScreensDirectory, fileName + extension);

    public static UIScreenAsset Screen(string name, string fileName, Point size, Type screenClass) => new()
    {
        Name = name,
        SourceXamlFile = fileName + ".xaml",
        ScreenClassName = screenClass.FullName!,
        PreviewResolution = size,
        IsModal = true,
        FillView = true,
    };

    public static void Save(string fileName, UIScreenNode window, UIScreenAsset screen)
    {
        var document = new UIScreenDocument();
        document.SetRoot(window);
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenUiWriter.ScreensDirectory));
        File.WriteAllText(Path.Combine(EngineEnvironment.ProjectPath, PathOf(fileName, ".xaml")), new UIScreenXamlSerializer().Serialize(document));
        EditorAssetWriterService.SaveAsset(PathOf(fileName, ".uiscreen"), screen);
        EditorAssetCatalogService.Add(screen.Id, screen.Name, PathOf(fileName, ".uiscreen"));
    }

    public static UIScreenNode Named(this UIScreenNode node, string name)
    {
        node.Name = name;
        return node;
    }

    public static UIScreenNode Hidden(this UIScreenNode node)
    {
        node.SetProperty("Opacity", "0");
        return node;
    }

    /// <summary>The game widens its sprites around their middle.</summary>
    public static UIScreenNode Widened(this UIScreenNode node, float scale)
    {
        OptionsScreenUiWriter.SetTransform(node, $"Scale=\"{OptionsScreenUiWriter.Text(scale)},1\" Origin=\"0.5,0.5\"");
        return node;
    }

    /// <summary>A layer whose children may go out of it.</summary>
    public static UIScreenNode Layer(string name)
    {
        UIScreenNode layer = TitleScreenUiWriter.Canvas(name);
        layer.SetProperty("ClipToBounds", "False");
        return layer;
    }

    public static UIScreenActionData Opacity(string element, float from, float to, double start, double pictures)
        => OptionsScreenUiWriter.Animate(element, UIBuiltInAnimationTargets.Paths.Opacity, OptionsScreenUiWriter.Value(from),
            OptionsScreenUiWriter.Value(to), OptionsScreenMotion.Seconds(start), OptionsScreenMotion.Seconds(pictures));

    public static UIScreenActionData Show(string element, double start) => Opacity(element, 1, 1, start, 0);

    public static UIScreenActionData Hide(string element) => Opacity(element, 0, 0, 0, 0);

    public static UIScreenActionData Widen(string element, float from, float to, double start, double pictures)
        => Scale(element, new Vector2(from, 1), new Vector2(to, 1), start, pictures);

    public static UIScreenActionData Scale(string element, Vector2 from, Vector2 to, double start, double pictures)
        => OptionsScreenUiWriter.Animate(element, UIBuiltInAnimationTargets.Paths.RenderTransformScale, OptionsScreenUiWriter.Value(from.X, from.Y),
            OptionsScreenUiWriter.Value(to.X, to.Y), OptionsScreenMotion.Seconds(start), OptionsScreenMotion.Seconds(pictures));

    /// <summary>A world change can leave a veil over the UI; what a screen shows first is black already.</summary>
    public static UIScreenActionData RemoveVeil() => TitleScreenUiWriter.Fade(Color.Transparent, Color.Transparent, 0);

    public static UIScreenActionData Wait() => new() { Type = UIScreenActionType.WaitAnimations };

    public static UIScreenActionData Play(string animation) => new() { Type = UIScreenActionType.PlayAnimation, Target = animation };

    public static UIScreenActionData Open(string screen, string parameter = "", string value = "")
    {
        var open = new UIScreenActionData { Type = UIScreenActionType.OpenScreen, Target = screen };
        if (parameter.Length > 0)
            open.Parameters.Add(parameter, value);
        return open;
    }

    public static UIScreenActionData Close() => new() { Type = UIScreenActionType.CloseScreen };

    /// <summary>A parameter whose first value is its default.</summary>
    public static UIScreenParameterData Parameter(string name, params string[] values)
    {
        var parameter = new UIScreenParameterData { Name = name, Default = values[0] };
        parameter.Options.AddRange(values.Select(value => new UIScreenParameterOptionData { Value = value }));
        return parameter;
    }

    public static UIScreenParameterChoiceData Choice(string parameter, params (string Value, string Text)[] texts)
    {
        var choice = new UIScreenParameterChoiceData { Parameter = parameter };
        foreach ((string value, string text) in texts)
            choice.Values.Add(value, text);
        return choice;
    }

    public static UIScreenCommandData Command(string name, params UIScreenActionData[] actions)
    {
        var command = new UIScreenCommandData { Name = name };
        command.Actions.AddRange(actions);
        return command;
    }
}
