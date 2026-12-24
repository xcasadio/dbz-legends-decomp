using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The blasts against the bodies of the fighters and the ground.</summary>
public sealed class KiBlastBodyContactsTests
{
    private const float Half = BattleCollision.FighterSize / 2;

    private readonly KiBlastBodyContacts _contacts = new();
    private readonly FixedHits _hits = new(_ => KiBlastResponse.Hit);

    private void AddFighter(int seat, Vector3 position) => _contacts.Add(seat, new ArenaBody(position, hasLimits: false));

    private KiBlastProjectile Fly(int rate, Vector3 position, Vector3 direction)
    {
        var blast = new KiBlastProjectile(KiAttackValues.Settings, _contacts, _hits, new Random(1));
        blast.Launch(0, 1, position, Vector3.Normalize(direction));
        for (int i = 0; i < 3 * rate; i++)
            blast.Update(1f / rate, i / (float)rate);
        return blast;
    }

    [Theory]
    [InlineData(10)]
    [InlineData(60)]
    [InlineData(144)]
    public void A_blast_touches_the_opponent_behind_a_teammate(int rate)
    {
        AddFighter(0, Vector3.Zero);
        AddFighter(1, new Vector3(100, 0, 0));
        AddFighter(3, new Vector3(400, 0, 0));
        // The height of the hand of the first fighter.
        Fly(rate, new Vector3(30, 45, 0), Vector3.UnitX);

        HitRequest hit = Assert.Single(_hits.Hits);
        Assert.Equal(3, hit.Target);
        Assert.Equal(400 - Half, hit.Position.X, 0.1);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(49, true)]
    [InlineData(51, false)]
    public void A_body_goes_from_the_feet_to_the_head(float height, bool isTouched)
    {
        AddFighter(3, new Vector3(200, 100, 0));
        Fly(60, new Vector3(30, 100 + height, 0), Vector3.UnitX);

        Assert.Equal(isTouched, _hits.Hits.Count == 1);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(144)]
    public void The_ground_stops_a_blast(int rate)
    {
        AddFighter(0, Vector3.Zero);
        KiBlastProjectile blast = Fly(rate, new Vector3(30, 45, 0), new Vector3(1, -1, 0));

        Assert.Equal(KiBlastEnd.Stage, blast.End);
        Assert.Equal(0, blast.Position.Y, 0.01);
        Assert.Empty(_hits.Hits);
    }

    [Fact]
    public void A_fighter_above_the_ground_is_touched_first()
    {
        AddFighter(3, new Vector3(60, 0, 0));
        Fly(10, new Vector3(30, 45, 0), new Vector3(1, -1, 0));

        Assert.Equal(3, Assert.Single(_hits.Hits).Target);
    }

    [Fact]
    public void The_nearest_fighter_is_touched_first()
    {
        AddFighter(3, new Vector3(400, 0, 0));
        AddFighter(4, new Vector3(200, 0, 0));
        Fly(10, new Vector3(30, 45, 0), Vector3.UnitX);

        Assert.Equal(4, Assert.Single(_hits.Hits).Target);
    }
}
