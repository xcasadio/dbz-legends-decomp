namespace DbzLegendsGame.Menus;

/// <summary>What one player asks the choice of the teams during one update. The directions are held; the two others are pressed
/// in this update.</summary>
public readonly record struct TeamSelectionInput
{
    public bool Left { get; init; }
    public bool Right { get; init; }
    public bool Up { get; init; }
    public bool Down { get; init; }
    public bool Confirm { get; init; }
    public bool Cancel { get; init; }
}
