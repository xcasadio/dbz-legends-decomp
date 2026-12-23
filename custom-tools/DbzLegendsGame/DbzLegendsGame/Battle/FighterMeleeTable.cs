using System.Text.Json;
using System.Text.Json.Serialization;

namespace DbzLegendsGame.Battle;

/// <summary>The melee values of every fighter.</summary>
public sealed record FighterMeleeTable : IJsonOnDeserialized
{
    public required IReadOnlyList<FighterMeleeStats> Fighters { get; init; }

    /// <param name="number">The number of the fighter, 1 to 38.</param>
    /// <exception cref="KeyNotFoundException">No fighter has this number.</exception>
    public FighterMeleeStats Of(int number)
        => Fighters.FirstOrDefault(fighter => fighter.Number == number)
           ?? throw new KeyNotFoundException($"No melee values for the fighter {number}.");

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (Fighters.Count == 0 || Fighters.DistinctBy(fighter => fighter.Number).Count() != Fighters.Count)
            throw new JsonException("The melee table needs fighters, each one once.");
    }
}

/// <summary>
/// What the attacks of one fighter cost and what they add to POWER BALANCE. Their movements and times are the same for every
/// fighter: see <see cref="BattleMeleeSettings"/>.
/// </summary>
public sealed record FighterMeleeStats : IJsonOnDeserialized
{
    public required int Number { get; init; }

    /// <summary>What an attack costs without the aura. With the aura it costs nothing more than the aura.</summary>
    public required MeleeAttackValues Ki { get; init; }
    public required float CounterKi { get; init; }
    public required float EscapeKi { get; init; }
    public required float AssistKi { get; init; }

    /// <summary>What an attack that lands adds to POWER BALANCE.</summary>
    public required MeleeAttackValues Gauge { get; init; }
    public required MeleeAttackValues AuraGauge { get; init; }
    public required float CounterGauge { get; init; }
    public required float AuraCounterGauge { get; init; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (Number <= 0)
            throw new JsonException($"{Number} is not the number of a fighter.");
        if (!Ki.AreAll(IsValid) || !Gauge.AreAll(IsValid) || !AuraGauge.AreAll(IsValid)
            || !IsValid(CounterKi) || !IsValid(EscapeKi) || !IsValid(AssistKi) || !IsValid(CounterGauge) || !IsValid(AuraCounterGauge))
        {
            throw new JsonException($"The fighter {Number} has a negative melee value.");
        }
    }

    private static bool IsValid(float value) => float.IsFinite(value) && value >= 0;
}
