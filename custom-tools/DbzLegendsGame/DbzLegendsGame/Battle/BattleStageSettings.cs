namespace DbzLegendsGame.Battle;

/// <summary>The values of the arenas and of the start of a battle, in seconds and in world units.</summary>
public sealed record BattleStageSettings
{
    /// <summary>From the point the camera looks at to the backdrop, along the ground.</summary>
    public required float BackdropDistance { get; init; }

    /// <summary>How many times the pair of pictures of the backdrop goes by in one turn of the camera.</summary>
    public required float BackdropPairsPerTurn { get; init; }

    /// <summary>The side of the square that the picture of the ground covers, in world units.</summary>
    public required float GroundPictureSize { get; init; }

    /// <summary>The movement of the camera from the opening shot to the fight.</summary>
    public required float EntranceSeconds { get; init; }

    public required float StartHealth { get; init; }
}
