namespace DbzLegendsGame.Menus;

/// <summary>The screen over a battle that is paused. The game only writes PAUSE; the three ways to go on are of the project.</summary>
public sealed class BattlePauseScreen : VsMenuScreen
{
    // The names the converter gives.
    public const string ScreenName = "BattlePause";
    public const string ResumeCommand = "Resume";
    public const string RestartCommand = "Restart";
    public const string FighterSelectCommand = "FighterSelect";

    protected override void OnCommand(string name)
    {
        switch (name)
        {
            case ResumeCommand:
                Menu.ResumeBattle();
                break;
            case RestartCommand:
                Menu.Session.Rematch();
                break;
            case FighterSelectCommand:
                Menu.Session.ReturnToFighterSelect();
                break;
        }
    }
}
