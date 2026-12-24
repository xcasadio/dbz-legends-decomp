namespace DbzLegendsGame.Menus;

/// <summary>
/// The actions of the menus where each player has a cursor of its own, as the converter names them in
/// <c>game-input.buttonsMapping</c>. The button screen does not change them. A key presses the action of every player, so the
/// keyboard has its own actions, and <see cref="MenuInput"/> reads them for one player only.
/// </summary>
public static class MenuActions
{
    public const string Left = "menu-left";
    public const string Right = "menu-right";
    public const string Up = "menu-up";
    public const string Down = "menu-down";
    public const string Confirm = "menu-confirm";
    public const string Cancel = "menu-cancel";

    public const string KeyLeft = "menu-key-left";
    public const string KeyRight = "menu-key-right";
    public const string KeyUp = "menu-key-up";
    public const string KeyDown = "menu-key-down";
    public const string KeyConfirm = "menu-key-confirm";
    public const string KeyCancel = "menu-key-cancel";
}
