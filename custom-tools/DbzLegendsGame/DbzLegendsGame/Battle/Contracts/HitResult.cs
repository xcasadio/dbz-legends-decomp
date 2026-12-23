namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What a blow did.</summary>
/// <param name="Reaction">What the target does; <see cref="FighterReaction.None"/> when it goes on with its action.</param>
/// <param name="Contribution">What the attacker adds to POWER BALANCE.</param>
/// <param name="Combo">The combo counter of the attacker after the blow.</param>
public readonly record struct HitResult(HitOutcome Outcome, FighterReaction Reaction = FighterReaction.None, float Contribution = 0, int Combo = 0);
