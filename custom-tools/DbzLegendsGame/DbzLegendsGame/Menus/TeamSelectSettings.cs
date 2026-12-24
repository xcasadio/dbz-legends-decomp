namespace DbzLegendsGame.Menus;

/// <summary>The values of the choice of the teams, written by the converter. The times are in seconds.</summary>
public sealed record TeamSelectSettings
{
    /// <summary>How long a direction is held before it repeats.</summary>
    public required double RepeatDelaySeconds { get; init; }
    public required double RepeatIntervalSeconds { get; init; }

    /// <summary>The colour level, out of 255, of what no player directs.</summary>
    public required int DimmedLevel { get; init; }

    /// <summary>From the start of the departure to the moment the music starts to fade.</summary>
    public required double MusicFadeDelaySeconds { get; init; }
    public required double MusicFadeSeconds { get; init; }
}
