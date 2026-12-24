using DbzLegendsGame.Battle.Contracts;
using MGUI.Core.UI;

namespace DbzLegendsGame.Menus;

/// <summary>
/// The screen that names the winner (VS.EXE, FUN_800313f4). The game then goes back to the title; the project proposes three
/// ways to go on.
/// </summary>
public sealed class BattleResultScreen : VsMenuScreen
{
    // The names the converter gives.
    public const string WinnerElement = "winnerName";
    public const string Player1Sprite = "vs-result-1p";
    public const string Player2Sprite = "vs-result-2p";
    public const string AiSprite = "vs-result-com";
    public const string RematchCommand = "Rematch";
    public const string FighterSelectCommand = "FighterSelect";
    public const string ModeSelectCommand = "ModeSelect";

    /// <summary>The sprite of the name of the winner: that of a player only for a team this player directed.</summary>
    /// <exception cref="ArgumentNullException">No battle has ended.</exception>
    public static string SpriteOf(BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Configuration.TeamOf(result.Winner).Controller switch
        {
            BattleController.Player1 => Player1Sprite,
            BattleController.Player2 => Player2Sprite,
            _ => AiSprite,
        };
    }

    /// <summary>The image of a winner. Each name has its own place.</summary>
    public static string ElementOf(string sprite) => WinnerElement + sprite[(sprite.LastIndexOf('-') + 1)..];

    protected override void OnLoaded()
    {
        // The world opened alone, without a battle, shows the default one won by its first team.
        BattleResult result = Menu.Session.LastResult ?? new BattleResult(BattleSide.Team1, Menu.Session.Configuration);
        string winner = SpriteOf(result);
        foreach (string sprite in new[] { Player1Sprite, Player2Sprite, AiSprite })
            FindControl<MGImage>(ElementOf(sprite)).Visibility = sprite == winner ? Visibility.Visible : Visibility.Hidden;
    }

    protected override void OnCommand(string name)
    {
        switch (name)
        {
            case RematchCommand:
                Menu.Session.Rematch();
                break;
            case FighterSelectCommand:
                Menu.Session.ReturnToFighterSelect();
                break;
            case ModeSelectCommand:
                Menu.Session.ReturnToModeSelect();
                break;
        }
    }
}
