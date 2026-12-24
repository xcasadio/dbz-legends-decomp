namespace DbzLegendsGame.Battle;

public enum FighterExpression
{
    Normal,
    Hurt,
    Attacking,
}

/// <summary>The sprites of the heads, written by the converter and shown by the display.</summary>
public static class FighterPortraits
{
    /// <param name="character">The number of the character, from 1.</param>
    public static string SpriteName(int character, FighterExpression expression) => expression switch
    {
        FighterExpression.Normal => $"face-{character:D2}-normal",
        FighterExpression.Hurt => $"face-{character:D2}-hurt",
        FighterExpression.Attacking => $"face-{character:D2}-attacking",
        _ => throw new ArgumentOutOfRangeException(nameof(expression)),
    };
}
