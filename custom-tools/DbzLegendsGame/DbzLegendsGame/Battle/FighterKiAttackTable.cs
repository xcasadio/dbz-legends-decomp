namespace DbzLegendsGame.Battle;

/// <summary>The ki blasts and the aura of every fighter.</summary>
public sealed record FighterKiAttackTable
{
    public required IReadOnlyList<FighterKiAttackStats> Fighters { get; init; }

    /// <param name="number">The number of the fighter, 1 to 38.</param>
    /// <exception cref="KeyNotFoundException">No fighter has this number.</exception>
    public FighterKiAttackStats Of(int number)
        => Fighters.FirstOrDefault(fighter => fighter.Number == number)
           ?? throw new KeyNotFoundException($"No ki attack for the fighter {number}.");
}

/// <summary>The ki blasts and the aura of one fighter, in world units.</summary>
public sealed record FighterKiAttackStats
{
    public required int Number { get; init; }

    /// <summary>The blasts of a full charge.</summary>
    public required int Shots { get; init; }
    public required float KiPerShot { get; init; }
    public required float Power { get; init; }

    /// <summary>Where a blast leaves from, for a level, a low and a high aim.</summary>
    public required HandPlace LevelHand { get; init; }
    public required HandPlace LowHand { get; init; }
    public required HandPlace HighHand { get; init; }

    /// <summary>The scale of the charge flame.</summary>
    public required float FlameWidth { get; init; }
    public required float FlameHeight { get; init; }

    /// <summary>The colour of the aura, 0 to 9.</summary>
    public required int AuraColor { get; init; }

    /// <summary>The aura of a fighter that moves, and of one that stays.</summary>
    public required AuraShape MotionAura { get; init; }
    public required AuraShape UprightAura { get; init; }
}

/// <summary>A place from the ground point of the fighter: towards its opponent, and up.</summary>
public readonly record struct HandPlace(float Forward, float Height);

/// <summary>The place and the size of one form of the aura.</summary>
/// <param name="Height">Its centre, above the ground point of the fighter.</param>
/// <param name="Width">The scale of the model across its axis.</param>
/// <param name="Length">The scale of the model along its axis.</param>
public readonly record struct AuraShape(float Height, float Width, float Length);
