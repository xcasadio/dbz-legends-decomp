using CasaEngine.Framework.UI;

namespace DbzLegendsGame.Menus;

/// <summary>A screen of the VS mode: its data hold the layout and the animations, its class holds the rules.</summary>
public abstract class VsMenuScreen : DataDrivenScreen
{
    private VsMenuGame? _menu;

    /// <summary>What the screen asks of the game. A test sets it before the screen loads.</summary>
    internal VsMenuGame Menu
    {
        get => _menu ??= VsMenuGame.Of(Game);
        set => _menu = value;
    }
}
