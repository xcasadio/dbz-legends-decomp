namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The only place that decides what a blow does, ki blasts included.</summary>
public interface IHitResolver
{
    /// <summary>Asked when a blast meets a fighter, before anything happens. Changes nothing.</summary>
    KiBlastResponse RespondToKiBlast(int shooter, int target);

    /// <summary>Applies a blow and announces what it did.</summary>
    HitResult Resolve(in HitRequest hit);
}
