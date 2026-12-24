namespace DbzLegendsGame.Battle;

public enum BattlePhase
{
    /// <summary>The arena is shown until START.</summary>
    Opening,

    /// <summary>The camera goes to the fighters, which do not act yet.</summary>
    Entering,
    Fighting,
    KnockOut,
    SuperAttack,
    Finished,
}
