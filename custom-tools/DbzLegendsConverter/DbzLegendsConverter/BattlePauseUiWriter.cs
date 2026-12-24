using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsGame.Menus;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the screen of a paused battle, whose class is <see cref="BattlePauseScreen"/>: the picture PAUSE at its place in the
/// game (FUN_80062a1c @ 0x80062A1C of VS.EXE), then the ways to go on, which are of the project. The battle stays visible.
/// </summary>
public static class BattlePauseUiWriter
{
    public const string PictureElement = "pause";

    /// <summary>Where the game writes PAUSE, and its size (0x80062A1C).</summary>
    public static readonly Rectangle PicturePlace = new(0x78, 0x6C, 0x50, 0x18);

    private const string FileName = "battle_pause";
    private const int ChoicesTop = 140;

    public static readonly string ScreenRelativePath = VsScreens.PathOf(FileName, ".uiscreen");

    /// <summary>The ways to go on, from top to bottom: the command, which also names the button, and its text.</summary>
    public static readonly IReadOnlyList<(string Command, string Text)> Choices =
    [
        (BattlePauseScreen.ResumeCommand, "RESUME"),
        (BattlePauseScreen.RestartCommand, "RESTART"),
        (BattlePauseScreen.FighterSelectCommand, "FIGHTER SELECT"),
    ];

    public static void Write(Point screenSize)
        => VsScreens.Save(FileName, BuildWindow(screenSize), BuildScreen(screenSize));

    private static UIScreenNode BuildWindow(Point screenSize)
    {
        UIScreenNode window = TitleScreenUiWriter.Window(screenSize);
        window.SetProperty("Background", "Transparent");
        UIScreenNode layer = VsScreens.Layer("layer");
        window.AddChild(layer);
        layer.AddChild(OptionsScreenUiWriter.Image(new OptionsSprite("hud-pause", string.Empty,
            new Rectangle(Point.Zero, PicturePlace.Size), PicturePlace.Location)).Named(PictureElement));
        for (int i = 0; i < Choices.Count; i++)
            layer.AddChild(BattleResultUiWriter.Button(Choices[i].Command, Choices[i].Text, BattleResultUiWriter.ChoicePlace(screenSize, ChoicesTop, i)));
        return window;
    }

    private static UIScreenAsset BuildScreen(Point screenSize)
    {
        UIScreenAsset screen = VsScreens.Screen(BattlePauseScreen.ScreenName, FileName, screenSize, typeof(BattlePauseScreen));
        screen.DefaultFocus = BattleResultUiWriter.ButtonElement(BattlePauseScreen.ResumeCommand);
        screen.FocusWrap = UIScreenFocusWrap.Vertical;
        screen.NavigationDirections = UIScreenNavigationDirections.Vertical;
        // START goes on with the battle, as in the game. On the keyboard its key confirms, and Escape goes on.
        screen.CancelCommand = BattlePauseScreen.ResumeCommand;
        screen.InputCommands.Add(new UIScreenInputCommandData { Input = TitleScreenUiWriter.PauseInputName, Command = BattlePauseScreen.ResumeCommand });
        foreach ((string command, _) in Choices)
        {
            screen.FocusMarkers.Add(new UIScreenFocusMarkerData
            {
                Element = BattleResultUiWriter.ButtonElement(command), Marker = BattleResultUiWriter.LightElement(command),
            });
            // The class goes to the next world.
            screen.UICommands.Add(command == BattlePauseScreen.ResumeCommand
                ? VsScreens.Command(command, VsScreens.Close())
                : VsScreens.Command(command));
        }

        return screen;
    }
}
