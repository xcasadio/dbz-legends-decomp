namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A blow that is about to reach a fighter.</summary>
/// <param name="Attacker">The seat of the attacker.</param>
/// <param name="SecondsBeforeHit">Goes down to 0, when the blow lands.</param>
/// <param name="CanCounter">Asking for the counter now would work.</param>
public readonly record struct IncomingAttack(int Attacker, FighterAction Attack, float SecondsBeforeHit, bool CanCounter);
