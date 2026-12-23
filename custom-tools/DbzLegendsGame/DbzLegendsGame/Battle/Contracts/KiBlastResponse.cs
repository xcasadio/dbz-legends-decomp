namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What a ki blast does when it meets a fighter.</summary>
public enum KiBlastResponse
{
    /// <summary>The blast disappears, and the rules of the blows decide the rest, the guard included.</summary>
    Hit,

    /// <summary>The blast leaves in another direction.</summary>
    Deflect,

    /// <summary>The blast goes on, as if nobody was there.</summary>
    PassThrough,
}
