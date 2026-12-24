using DbzLegendsGame.Battle;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class FighterAiTargetingTests
{
    private const float Update = 1f / 60;
    private static readonly bool[] All = [true, true, true];

    private static FighterAiTargeting Fighter(int rank) => new(rank, FighterAiValues.Settings.RetaliationSeconds);

    private static int Hold(FighterAiTargeting fighter, double seconds, bool[] standing, int active = 0, bool isActive = false, bool isFree = true)
    {
        for (int i = (int)Math.Round(seconds / Update); i > 0; i--)
            fighter.Update(standing, active, isActive, isFree, Update);
        return fighter.Target;
    }

    [Theory]
    [InlineData(0, 3, 0)]
    [InlineData(1, 3, 1)]
    [InlineData(2, 3, 2)]
    [InlineData(1, 2, 1)]
    [InlineData(2, 2, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(2, 1, 0)]
    public void The_first_target_has_the_same_rank_or_is_the_active_opponent(int rank, int opponents, int expected)
        => Assert.Equal(expected, Hold(Fighter(rank), Update, All[..opponents]));

    [Fact]
    public void A_defeated_target_is_replaced_at_once_by_the_active_opponent()
    {
        FighterAiTargeting fighter = Fighter(1);
        Hold(fighter, 1, All);

        Assert.Equal(2, Hold(fighter, Update, [false, false, true], active: 2, isFree: false));
    }

    [Fact]
    public void A_fighter_hit_by_another_one_aims_at_it_for_three_seconds()
    {
        FighterAiTargeting fighter = Fighter(1);
        Hold(fighter, 1, All);

        fighter.HitBy(2, isActive: false);

        Assert.Equal(2, fighter.Target);
        Assert.Equal(2, Hold(fighter, 2.9, All));
        Assert.Equal(1, Hold(fighter, 0.2, All));
    }

    [Fact]
    public void A_busy_fighter_keeps_its_target_after_the_three_seconds()
    {
        FighterAiTargeting fighter = Fighter(1);
        fighter.HitBy(2, isActive: false);

        Assert.Equal(2, Hold(fighter, 5, All, isFree: false));
        Assert.Equal(1, Hold(fighter, Update, All));
    }

    [Fact]
    public void The_active_fighter_does_not_change_its_target_when_it_is_hit()
    {
        FighterAiTargeting fighter = Fighter(0);

        fighter.HitBy(2, isActive: true);

        Assert.Equal(0, Hold(fighter, 1, All, isActive: true));
    }
}
