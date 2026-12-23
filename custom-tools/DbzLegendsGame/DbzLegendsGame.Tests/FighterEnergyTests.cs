using DbzLegendsGame.Battle;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class FighterEnergyTests
{
    public static TheoryData<int> Rates => new(FlightValues.Rates);

    private static FighterEnergy Energy(float ki, bool aura = false, FighterFlightStats? stats = null)
    {
        var energy = new FighterEnergy(FlightValues.Settings, stats ?? FlightValues.First);
        energy.SetKi(ki);
        energy.SetAura(aura);
        return energy;
    }

    /// <summary>Updates until the condition is true; returns the time it took.</summary>
    private static double Until(FighterEnergy energy, int rate, bool charging, Func<bool> condition)
    {
        int updates = 0;
        while (!condition())
        {
            Assert.True(updates < rate * 60, "This never happened in one minute.");
            energy.Update(1f / rate, charging);
            updates++;
        }

        return (double)updates / rate;
    }

    [Fact]
    public void A_fighter_starts_with_the_ki_of_the_game_and_no_aura()
    {
        var energy = new FighterEnergy(FlightValues.Settings, FlightValues.First);

        Assert.Equal((16000f, false, false), (energy.Ki, energy.HasAura, energy.IsExhausted));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_charge_fills_half_of_the_ki_in_1_34_seconds_then_stops(int rate)
    {
        FighterEnergy energy = Energy(8000);

        Assert.InRange(Until(energy, rate, charging: true, () => energy.Ki >= 16000), 1.28, 1.40);

        for (int i = 0; i < rate; i++)
            energy.Update(1f / rate, isCharging: true);
        Assert.Equal(16000, energy.Ki);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Two_seconds_of_aura_cost_1675(int rate)
    {
        FighterEnergy energy = Energy(16000, aura: true);

        for (int i = 0; i < 2 * rate; i++)
            energy.Update(1f / rate, isCharging: false);

        Assert.InRange(16000 - energy.Ki, 1675 * 0.97, 1675 * 1.03);
    }

    // Measured for the fighter 25: 64 per step.
    [Fact]
    public void The_aura_has_the_cost_of_the_fighter()
    {
        FighterEnergy energy = Energy(16000, aura: true, FlightValues.Slowest);

        energy.Update((float)FlightValues.Step, isCharging: false);

        Assert.Equal(16000 - 64, energy.Ki, 1);
    }

    [Fact]
    public void The_aura_prevents_the_charge_and_nothing_changes_at_rest()
    {
        FighterEnergy energy = Energy(8000, aura: true);
        energy.Update(1, isCharging: true);
        Assert.True(energy.Ki < 8000);

        energy = Energy(8000);
        energy.Update(1, isCharging: false);
        Assert.Equal(8000, energy.Ki);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Without_ki_the_aura_goes_out_and_the_fighter_is_stuck_for_3_06_seconds(int rate)
    {
        FighterEnergy energy = Energy(700, aura: true);

        double burning = Until(energy, rate, charging: false, () => energy.IsExhausted);
        Assert.InRange(burning, 300 / 837.6, 300 / 837.6 + 1.0 / rate);
        Assert.False(energy.HasAura);

        energy.SetAura(true);
        Assert.False(energy.HasAura);

        // The orders to charge have no effect either.
        double stuck = Until(energy, rate, charging: true, () => !energy.IsExhausted);
        Assert.InRange(burning + stuck, 300 / 837.6 + 3.06 - 0.01, 300 / 837.6 + 3.06 + 1.0 / rate);
        Assert.Equal(400, energy.Ki);

        energy.Update(1f / rate, isCharging: true);
        Assert.False(energy.IsExhausted);
        Assert.True(energy.Ki > 400);
    }

    [Fact]
    public void A_low_ki_exhausts_a_fighter_without_aura_too()
    {
        FighterEnergy energy = Energy(399);

        energy.Update(1f / 60, isCharging: false);

        Assert.True(energy.IsExhausted);
    }
}
