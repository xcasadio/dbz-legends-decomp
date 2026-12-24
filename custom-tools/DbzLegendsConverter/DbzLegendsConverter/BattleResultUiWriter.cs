using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsGame.Menus;
using MGUI.Core.UI.Animation.Targets;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the screen that names the winner of a battle, whose rules are in <see cref="BattleResultScreen"/>: the entrance of
/// FUN_800313f4 @ 0x800313F4 of VS.EXE, then the three ways to go on, which are of the project.
/// </summary>
public static class BattleResultUiWriter
{
    public const string ScreenName = "BattleResult";
    public const string BackgroundElement = "background";
    public const string WinElement = "win";
    public const string ChoicesElement = "choices";

    /// <summary>The words come from this far, the name of the winner from above and WIN from below (0x800313F4).</summary>
    public const int WordDistance = 128;

    /// <summary>The words take 8 steps of 0.05 s to their place; the picture lights up from the step 4 to the step 12, measured
    /// in the running game (docs/VS_SELECT_STUDY.md).</summary>
    public const float WordSeconds = 0.4f, LightStart = 0.2f, LightSeconds = 0.4f;

    private const string FileName = "battle_result";
    private const int ChoiceWidth = 120, ChoiceHeight = 15, ChoiceTop = 188;

    public static readonly string ScreenRelativePath = VsScreens.PathOf(FileName, ".uiscreen");

    /// <summary>The ways to go on, from top to bottom: the command, which also names the button, and its text.</summary>
    public static readonly IReadOnlyList<(string Command, string Text)> Choices =
    [
        (BattleResultScreen.RematchCommand, "REMATCH"),
        (BattleResultScreen.FighterSelectCommand, "FIGHTER SELECT"),
        (BattleResultScreen.ModeSelectCommand, "MODE SELECT"),
    ];

    public static string ButtonElement(string command) => "button" + command;

    /// <summary>The text of the chosen button, over the dimmed one.</summary>
    public static string LightElement(string command) => ButtonElement(command) + "Focus";

    public static void Write(VsResultSource source, Point screenSize)
    {
        ArgumentNullException.ThrowIfNull(source);
        VsScreens.Save(FileName, BuildWindow(source, screenSize), BuildScreen(screenSize));
    }

    private static UIScreenNode BuildWindow(VsResultSource source, Point screenSize)
    {
        UIScreenNode window = TitleScreenUiWriter.Window(screenSize);
        var panel = new UIScreenNode("OverlayPanel");
        window.AddChild(panel);
        OptionsSprite Sprite(string name) => source.Sprites.Single(sprite => sprite.Name == name);

        UIScreenNode back = VsScreens.Layer("backgroundLayer");
        back.AddChild(OptionsScreenUiWriter.Image(Sprite("vs-result-background")).Named(BackgroundElement).Hidden());
        panel.AddChild(back);

        // The names share one layer, which moves; the class shows one of them.
        UIScreenNode winner = VsScreens.Layer(BattleResultScreen.WinnerElement);
        OptionsScreenUiWriter.SetTransform(winner, $"Translation=\"0,{-WordDistance}\"");
        foreach (string name in new[] { BattleResultScreen.Player1Sprite, BattleResultScreen.Player2Sprite, BattleResultScreen.AiSprite })
            winner.AddChild(OptionsScreenUiWriter.Image(Sprite(name)).Named(BattleResultScreen.ElementOf(name)));
        panel.AddChild(winner);
        UIScreenNode win = VsScreens.Layer(WinElement);
        OptionsScreenUiWriter.SetTransform(win, $"Translation=\"0,{WordDistance}\"");
        win.AddChild(OptionsScreenUiWriter.Image(Sprite(VsResultSource.WinSprite)));
        panel.AddChild(win);

        UIScreenNode choices = VsScreens.Layer(ChoicesElement).Hidden();
        for (int i = 0; i < Choices.Count; i++)
            choices.AddChild(Button(Choices[i].Command, Choices[i].Text, ChoicePlace(screenSize, ChoiceTop, i)));
        panel.AddChild(choices);
        return window;
    }

    /// <summary>The place of a choice of a column in the middle of the screen.</summary>
    internal static Point ChoicePlace(Point screenSize, int top, int row) => new((screenSize.X - ChoiceWidth) / 2, top + row * ChoiceHeight);

    /// <summary>A choice written in white when it has the focus, over the battle or its picture.</summary>
    internal static UIScreenNode Button(string command, string text, Point place)
    {
        UIScreenNode button = OptionsScreenUiWriter.ImageButton(ButtonElement(command),
            new OptionsSprite(command, string.Empty, new Rectangle(0, 0, ChoiceWidth, ChoiceHeight), place));
        button.SetProperty("CommandName", command);
        // The picture behind is bright.
        foreach (string color in new[] { "Background", "SelectedBackground" })
            button.SetProperty(color, "Black * 0.75");
        var texts = new UIScreenNode("OverlayPanel");
        button.AddChild(texts);
        texts.AddChild(Text("Gray"));
        texts.AddChild(Text("White").Named(LightElement(command)));
        return button;

        UIScreenNode Text(string color)
        {
            var node = new UIScreenNode("TextBlock");
            node.SetProperty("Text", text);
            node.SetProperty("FontSize", "9");
            node.SetProperty("Foreground", color);
            node.SetProperty("HorizontalAlignment", "Center");
            node.SetProperty("VerticalAlignment", "Center");
            return node;
        }
    }

    private static UIScreenAsset BuildScreen(Point screenSize)
    {
        UIScreenAsset screen = VsScreens.Screen(ScreenName, FileName, screenSize, typeof(BattleResultScreen));
        screen.DefaultFocus = ButtonElement(Choices[0].Command);
        screen.FocusWrap = UIScreenFocusWrap.Vertical;
        screen.NavigationDirections = UIScreenNavigationDirections.Vertical;
        screen.OnOpenCommand = VsScreens.OpenCommandName;
        foreach ((string command, _) in Choices)
            screen.FocusMarkers.Add(new UIScreenFocusMarkerData { Element = ButtonElement(command), Marker = LightElement(command) });

        UIScreenActionData Move(string element, float from) => OptionsScreenUiWriter.Animate(element,
            UIBuiltInAnimationTargets.Paths.RenderTransformTranslation, OptionsScreenUiWriter.Value(0, from), OptionsScreenUiWriter.Value(0, 0), 0, WordSeconds);
        UIScreenActionData Light(string element, float start, float seconds) => OptionsScreenUiWriter.Animate(element,
            UIBuiltInAnimationTargets.Paths.Opacity, OptionsScreenUiWriter.Value(0), OptionsScreenUiWriter.Value(1), start, seconds);
        screen.UICommands.Add(VsScreens.Command(VsScreens.OpenCommandName, VsScreens.RemoveVeil(),
            Move(BattleResultScreen.WinnerElement, -WordDistance), Move(WinElement, WordDistance),
            Light(BackgroundElement, LightStart, LightSeconds), Light(ChoicesElement, LightStart + LightSeconds, 0), VsScreens.Wait()));
        // The class goes to the next world.
        foreach ((string command, _) in Choices)
            screen.UICommands.Add(VsScreens.Command(command));
        return screen;
    }
}
