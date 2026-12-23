namespace DbzLegendsGame.Menus;

/// <summary>How a held direction repeats, in seconds.</summary>
/// <param name="Delay">From the press to the first repeat.</param>
/// <param name="Interval">From one repeat to the next.</param>
public readonly record struct HeldRepeat(double Delay, double Interval);
