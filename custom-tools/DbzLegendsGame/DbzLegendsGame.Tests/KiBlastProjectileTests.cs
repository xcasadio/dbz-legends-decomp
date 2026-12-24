using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class KiBlastProjectileTests
{
    public static TheoryData<int> Rates => [10, .. FlightValues.Rates];

    private static (KiBlastProjectile Blast, FixedHits Hits) Launch(KiBlastResponse response, int seed, params (int? Fighter, float X)[] planes)
        => Launch(_ => response, seed, planes);

    private static (KiBlastProjectile Blast, FixedHits Hits) Launch(Func<int, KiBlastResponse> response, int seed, params (int? Fighter, float X)[] planes)
    {
        var hits = new FixedHits(response);
        var blast = new KiBlastProjectile(KiAttackValues.Settings, new PlaneContacts(planes), hits, new Random(seed));
        blast.Launch(0, 3, new Vector3(0, 45, 0), Vector3.UnitX);
        return (blast, hits);
    }

    private static void Fly(KiBlastProjectile blast, int rate, double seconds = 3)
    {
        for (int i = 0; i < Math.Round(seconds * rate); i++)
            blast.Update(1f / rate, i / (float)rate);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_blast_that_meets_nothing_disappears_after_1280_units(int rate)
    {
        (KiBlastProjectile blast, _) = Launch(KiBlastResponse.Hit, 1);
        Fly(blast, rate, 1);
        Assert.True(blast.IsFlying);
        Assert.Equal(638.1, blast.Position.X, 0.5);

        Fly(blast, rate, 2);
        Assert.Equal((false, KiBlastEnd.TimeOver), (blast.IsFlying, blast.End));
        Assert.Equal(1280, blast.Position.X, 1.0);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void It_crosses_a_teammate_and_touches_the_opponent(int rate)
    {
        (KiBlastProjectile blast, FixedHits hits) = Launch(KiBlastResponse.Hit, 1, (0, 5), (1, 100), (3, 400), (4, 401));
        Fly(blast, rate);

        HitRequest hit = Assert.Single(hits.Hits);
        Assert.Equal((0, 3, FighterAction.Shoot, 3f), (hit.Attacker, hit.Target, hit.Attack, hit.Power));
        Assert.Equal(400, hit.Position.X, 0.1);
        Assert.Equal(400 / 638.1, hit.Time, 0.002);
        Assert.Equal(KiBlastEnd.Fighter, blast.End);
    }

    [Fact]
    public void It_crosses_a_fighter_who_cannot_be_touched()
    {
        (KiBlastProjectile blast, FixedHits hits) = Launch(seat => seat == 3 ? KiBlastResponse.PassThrough : KiBlastResponse.Hit, 1, (3, 100), (4, 400));
        Fly(blast, 30);

        Assert.Equal(4, Assert.Single(hits.Hits).Target);
    }

    [Fact]
    public void The_stage_stops_it_without_a_blow()
    {
        (KiBlastProjectile blast, FixedHits hits) = Launch(KiBlastResponse.Hit, 1, (null, 200), (3, 400));
        Fly(blast, 60);

        Assert.Equal(KiBlastEnd.Stage, blast.End);
        Assert.Equal(200, blast.Position.X, 0.1);
        Assert.Empty(hits.Hits);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_deflected_blast_goes_elsewhere_at_the_same_speed(int rate)
    {
        for (int seed = 0; seed < 20; seed++)
        {
            (KiBlastProjectile blast, FixedHits hits) = Launch(KiBlastResponse.Deflect, seed, (3, 300));
            Fly(blast, rate, 1);
            double afterwards = 638.1 * 1 - 300;

            Assert.True(blast.IsFlying);
            Assert.Empty(hits.Hits);
            Assert.NotEqual(Vector3.UnitX, blast.Direction);
            Assert.Equal(1, blast.Direction.Length(), 0.0001);
            Assert.Equal(afterwards, Vector3.Distance(blast.Position, new Vector3(300, 45, 0)), 0.5);

            Fly(blast, rate, 2);
            Assert.Equal(KiBlastEnd.TimeOver, blast.End);
            Assert.Equal(40 * FlightValues.Step, blast.Age, 0.001);
        }
    }

    [Fact]
    public void A_volley_is_at_the_same_places_at_every_rate()
    {
        Vector3[][] places = FlightValues.Rates.Select(PlacesAfterTwoSeconds).ToArray();

        Assert.All(places, blasts => Assert.Equal(20, blasts.Length));
        foreach (Vector3[] other in places.Skip(1))
            Assert.All(places[0].Zip(other), pair => Assert.True(Vector3.Distance(pair.First, pair.Second) < 0.1f, $"{pair.First} {pair.Second}"));
    }

    private static Vector3[] PlacesAfterTwoSeconds(int rate)
    {
        var launcher = new FieldLauncher();
        FighterEnergy energy = KiAttackValues.Energy();
        var volley = new KiBlastVolley(KiAttackValues.Settings, KiAttackValues.First, () => energy, launcher, new Random(5));
        volley.Start();
        volley.Update(true, 3);
        for (int i = 0; i < 2 * rate; i++)
        {
            foreach (KiBlastProjectile blast in launcher.Blasts)
                blast.Update(1f / rate, 0);
            volley.Update(false, 1f / rate);
        }

        return launcher.Blasts.Select(blast => blast.Position).ToArray();
    }

    private sealed class FieldLauncher : IKiBlastLauncher
    {
        public List<KiBlastProjectile> Blasts { get; } = [];

        public void Release(float charge, int shots)
        {
        }

        public void Launch(in KiBlastShot shot)
        {
            var blast = new KiBlastProjectile(KiAttackValues.Settings, new PlaneContacts(), new FixedHits(_ => KiBlastResponse.Hit), new Random(1));
            KiBlastAim aim = KiBlastAim.At(
                KiAttackValues.Settings, KiAttackValues.First, Vector3.Zero, Vector3.UnitX, new Vector3(500, 0, 0), shot.AimOffset);
            blast.Launch(0, 1, aim.Position, aim.Direction);
            blast.Update(shot.Age, 0);
            Blasts.Add(blast);
        }
    }

    // Fighter 1 at 982 and its opponent at 482, on the ground: measured in the emulator (task 1.2).
    [Fact]
    public void A_level_blast_leaves_from_the_hand()
    {
        KiBlastAim aim = KiBlastAim.At(
            KiAttackValues.Settings, KiAttackValues.First, new Vector3(982, 0, 0), Vector3.UnitX, new Vector3(482, 0, 0), Vector3.Zero);

        Assert.Equal(new Vector3(952, 45, 0), aim.Position);
        Assert.Equal(-Vector3.UnitX, aim.Direction);
    }

    [Theory]
    [InlineData(100, 20, 61)]
    [InlineData(-100, 22, 26)]
    public void The_slope_of_the_aim_chooses_the_hand(float height, float forward, float handHeight)
    {
        KiBlastAim aim = KiBlastAim.At(
            KiAttackValues.Settings, KiAttackValues.First, Vector3.Zero, Vector3.UnitX, new Vector3(90, height, 0), Vector3.Zero);
        KiBlastAim above = KiBlastAim.At(
            KiAttackValues.Settings, KiAttackValues.First, Vector3.Zero, Vector3.UnitX, new Vector3(0, height, 0), Vector3.Zero);

        Assert.Equal(new Vector3(forward, handHeight, 0), aim.Position);
        Assert.Equal(aim.Position, above.Position);
        Assert.Equal(new Vector3(0, Math.Sign(height), 0), above.Direction);
    }
}
