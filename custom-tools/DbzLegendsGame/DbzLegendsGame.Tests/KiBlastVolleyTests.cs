using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class KiBlastVolleyTests
{
    public static TheoryData<int> Rates => new(FlightValues.Rates);

    private static (KiBlastVolley Volley, RecordingLauncher Launcher, FighterEnergy Energy) Fire(
        int rate, double heldSeconds, FighterKiAttackStats? stats = null, float ki = 16000, int seed = 1)
    {
        var launcher = new RecordingLauncher();
        FighterEnergy energy = KiAttackValues.Energy(ki);
        var volley = new KiBlastVolley(KiAttackValues.Settings, stats ?? KiAttackValues.First, () => energy, launcher, new Random(seed));
        float seconds = 1f / rate;
        volley.Start();
        for (int i = 0; i < Math.Round(heldSeconds * rate); i++)
            volley.Update(true, seconds);
        for (int i = 1; i <= 3 * rate; i++)
        {
            launcher.Now = i / (double)rate;
            volley.Update(false, seconds);
        }

        return (volley, launcher, energy);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_long_charge_stops_at_its_maximum(int rate)
    {
        (KiBlastVolley volley, RecordingLauncher launcher, _) = Fire(rate, 5);

        Assert.True(volley.IsFinished);
        Assert.Equal((1f, 20), (volley.Charge, volley.Shots));
        Assert.Equal(20, launcher.Shots.Count);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_short_press_gives_one_blast(int rate) => Assert.Single(Fire(rate, 0).Launcher.Shots);

    // 1.003 s is not a whole number of updates: the nearest charge over it.
    [Theory]
    [InlineData(30, 31)]
    [InlineData(60, 61)]
    [InlineData(144, 145)]
    public void Half_a_charge_gives_half_the_blasts(int rate, int updates)
        => Assert.Equal(15, Fire(rate, updates / (double)rate, KiAttackValues.Third).Launcher.Shots.Count);

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_blasts_leave_at_the_rate_of_the_game(int rate)
    {
        List<double> departures = Fire(rate, 5).Launcher.Departures;

        for (int i = 0; i < departures.Count; i++)
            Assert.Equal(i * FlightValues.Step, departures[i], 0.0001);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Each_blast_is_paid_when_it_leaves(int rate) => Assert.Equal(12000, Fire(rate, 5).Energy.Ki);

    [Fact]
    public void A_volley_without_enough_ki_goes_to_its_end()
    {
        (_, RecordingLauncher launcher, FighterEnergy energy) = Fire(60, 5, ki: 1000);

        Assert.Equal((20, 0f), (launcher.Shots.Count, energy.Ki));
    }

    [Fact]
    public void A_blow_ends_the_charge_or_the_volley()
    {
        var launcher = new RecordingLauncher();
        FighterEnergy energy = KiAttackValues.Energy();
        var volley = new KiBlastVolley(KiAttackValues.Settings, KiAttackValues.First, () => energy, launcher, new Random(1));
        volley.Start();
        volley.Update(true, 1);
        volley.Cancel();
        volley.Update(false, 1);
        Assert.Empty(launcher.Shots);
        Assert.True(volley.IsFinished);

        volley.Start();
        volley.Update(true, 3);
        volley.Update(false, 0.12f);
        volley.Cancel();
        volley.Update(false, 1);
        Assert.Equal(3, launcher.Shots.Count);
    }

    [Fact]
    public void A_short_charge_aims_straight_and_the_others_within_their_spread()
    {
        for (int seed = 0; seed < 10; seed++)
            Assert.All(Fire(60, 0.3, seed: seed).Launcher.Shots, shot => Assert.Equal(Vector3.Zero, shot.AimOffset));

        CheckSpread(0.8, 10, 10);
        CheckSpread(5, 20, 10);
    }

    private static void CheckSpread(double heldSeconds, float horizontal, float vertical)
    {
        Vector3[] offsets = Enumerable.Range(0, 20).SelectMany(seed => Fire(60, heldSeconds, seed: seed).Launcher.Shots).Select(shot => shot.AimOffset).ToArray();

        Assert.InRange(offsets.Max(offset => Math.Abs(offset.X)), horizontal * 0.8f, horizontal);
        Assert.InRange(offsets.Max(offset => Math.Abs(offset.Z)), horizontal * 0.8f, horizontal);
        Assert.InRange(offsets.Max(offset => Math.Abs(offset.Y)), vertical * 0.8f, vertical);
    }
}
