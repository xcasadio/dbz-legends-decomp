namespace DbzLegendsGame.Menus;

public enum TeamSelectionState
{
    Choosing,

    /// <summary>A player left the screen.</summary>
    Cancelled,

    /// <summary>Both teams are confirmed.</summary>
    Confirmed,
}
