namespace DbzLegendsGame.Menus;

/// <summary>
/// The choice of the VS mode (RunVsModeScreen, SELECT.EXE @ 0x80030EF8). The class chooses the row that has the focus first and
/// keeps the mode the player chooses; the data does the rest.
/// </summary>
public sealed class VsModeSelectScreen : VsMenuScreen
{
    /// <summary>The button of a mode, as the converter names it.</summary>
    public static string RowElement(VsMode mode) => "row" + mode;

    /// <summary>The command of the row of a mode.</summary>
    public static string ChooseCommand(VsMode mode) => "Choose" + mode;

    protected override void OnLoaded() => SetDefaultFocus(RowElement(FirstMode(Menu.Session.LastMode, Menu.IsSecondGamePadConnected())));

    /// <summary>The last mode, or the first one of the list; two players need two gamepads to be proposed.</summary>
    public static VsMode FirstMode(VsMode? last, bool isSecondGamePadConnected)
    {
        VsMode mode = last ?? VsMode.PlayerVsPlayer;
        return mode == VsMode.PlayerVsPlayer && !isSecondGamePadConnected ? VsMode.PlayerVsAi : mode;
    }

    protected override void OnCommand(string name)
    {
        foreach (VsMode mode in Enum.GetValues<VsMode>())
        {
            if (name == ChooseCommand(mode))
                Menu.Session.RememberChoice(mode, Menu.Session.Places);
        }
    }
}
