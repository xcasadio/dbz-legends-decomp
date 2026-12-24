using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The animation of each moment of a fight.</summary>
public sealed class FighterCombatAnimatorTests
{
    private static string? Choose(MeleeArena arena, int seat, bool hasLanded = false)
        => FighterCombatAnimator.Choose(arena[seat], arena.Fighters.AttackOf(seat), hasLanded, MathF.Abs(arena.Fighters.MotionOf(seat).Direction.Y));

    [Fact]
    public void A_fighter_that_flies_has_no_animation_of_the_melee()
    {
        MeleeArena arena = new(60, 300);
        arena.Update();
        Assert.Null(Choose(arena, MeleeArena.Player));
    }

    [Fact]
    public void Both_strikes_are_shown()
    {
        HashSet<string?> shown = [];
        MeleeArena arena = new(60, 300);
        for (int i = 0; i < 20; i++)
        {
            arena.Attack(MeleeArena.Player, FighterAction.Strike);
            arena.Update();
            shown.Add(Choose(arena, MeleeArena.Player));
            arena.RunUntilFree(MeleeArena.Player);
        }

        Assert.Equal([FighterMeleeAnimationNames.FirstStrike, FighterMeleeAnimationNames.SecondStrike], shown.Order());
    }

    [Fact]
    public void A_launch_forward_steps_back_comes_then_strikes()
    {
        List<string?> shown = [];
        MeleeArena arena = new(60, 300);
        arena.Attack(MeleeArena.Player, FighterAction.LaunchForward);
        arena.Update();
        while (arena[MeleeArena.Player].Status.Action == FighterAction.LaunchForward)
        {
            if (shown.LastOrDefault() != Choose(arena, MeleeArena.Player))
                shown.Add(Choose(arena, MeleeArena.Player));
            arena.Update();
        }

        Assert.Equal([FighterAnimator.Back, FighterAnimator.Forward, FighterMeleeAnimationNames.LaunchForward], shown);
    }

    [Theory]
    [InlineData(ShotHeight.Level, FighterMeleeAnimationNames.ShootLevel)]
    [InlineData(ShotHeight.Low, FighterMeleeAnimationNames.ShootLow)]
    [InlineData(ShotHeight.High, FighterMeleeAnimationNames.ShootHigh)]
    public void A_fighter_shows_where_it_aims_while_it_loads_and_shoots(ShotHeight aim, string animation)
    {
        MeleeArena arena = new(60, 300, volley: new FakeVolley());
        arena.Hold(MeleeArena.Player, new FighterOrders { Shoot = true });
        arena.Run(0.5);
        Assert.Equal(animation, FighterCombatAnimator.Choose(arena[MeleeArena.Player], default, hasLanded: true, 0, aim));
        arena.Hold(MeleeArena.Player, default);
        arena.Run(0.2);
        Assert.Equal(animation, FighterCombatAnimator.Choose(arena[MeleeArena.Player], default, hasLanded: true, 0, aim));
    }

    [Theory]
    [InlineData(FighterAction.LaunchUp, FighterMeleeAnimationNames.LaunchedUp)]
    [InlineData(FighterAction.LaunchDown, FighterMeleeAnimationNames.LaunchedDown)]
    [InlineData(FighterAction.LaunchForward, FighterMeleeAnimationNames.LaunchedAway)]
    [InlineData(FighterAction.Strike, FighterMeleeAnimationNames.Stagger)]
    public void The_opponent_shows_what_the_blow_does(FighterAction attack, string animation)
    {
        MeleeArena arena = new(60, attack == FighterAction.Strike ? 60 : 100, height: 200, rivalHeight: 200);
        arena.Attack(MeleeArena.Player, attack);
        arena.RunUntil(() => arena.Of<HitLanded>().Any());
        Assert.Equal(animation, Choose(arena, MeleeArena.Rival));
    }

    [Fact]
    public void A_fighter_that_reaches_the_ground_bounces()
    {
        MeleeArena arena = new(60, 100, height: 200, rivalHeight: 200);
        arena.Attack(MeleeArena.Player, FighterAction.LaunchDown);
        arena.RunUntil(() => arena.Of<HitLanded>().Any());
        Assert.Equal(FighterMeleeAnimationNames.Bounce, Choose(arena, MeleeArena.Rival, hasLanded: true));
    }
}
