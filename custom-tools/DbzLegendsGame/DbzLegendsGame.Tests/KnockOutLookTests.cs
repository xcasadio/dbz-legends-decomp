using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Rendering.ScreenEffects;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class KnockOutLookTests
{
    private static readonly KnockOutEffect Effect = BattleValues.Rules.KnockOutEffect;

    private readonly KnockOutLook _look = new(BattleValues.Rules, null);

    // 19 changes from the step 23 to the step 5: the first one hides the fighter, and so does the last one (0x80056C64).
    [Fact]
    public void The_fighter_blinks_then_stays_hidden()
    {
        Assert.True(_look.IsShown(0));
        Assert.True(_look.IsShown(Effect.BlinkStart - 0.01f));
        for (int change = 0; change < 18; change++)
            Assert.Equal(change % 2 == 1, _look.IsShown(Effect.BlinkStart + (change + 0.5f) * Effect.BlinkSeconds));
        Assert.False(_look.IsShown(Effect.BlinkEnd + 0.01f));
        Assert.False(_look.IsShown(BattleValues.Rules.KnockOutSeconds));
    }

    [Fact]
    public void The_flash_rises_to_its_strength_then_leaves()
    {
        Assert.Equal(0, _look.FlashAt(Effect.FlashStart));
        Assert.Equal(Effect.FlashStrength / 2, _look.FlashAt((Effect.FlashStart + Effect.FlashPeak) / 2), 0.001f);
        Assert.Equal(1, _look.FlashAt(Effect.FlashPeak));
        Assert.Equal(0, _look.FlashAt(Effect.FlashPeak + Effect.FlashFadeSeconds), 0.001f);
        Assert.Equal(0, _look.FlashAt(BattleValues.Rules.KnockOutSeconds));
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Only_the_defeated_fighter_disappears(int rate)
    {
        var battle = new BattleFlow(BattleValues.Battle(), BattleValues.Rules);
        battle.Start();
        double time = 0;
        for (; battle.Phase != BattlePhase.Fighting; time += 1.0 / rate)
            battle.Update(1f / rate, (float)time);
        battle.Receive(new Battle.Contracts.FighterKnockedOut((float)time, 4));

        var hidden = new Dictionary<int, double>();
        while (battle.Phase != BattlePhase.KnockOut)
            battle.Update(1f / rate, (float)(time += 1.0 / rate));
        while (battle.Phase == BattlePhase.KnockOut)
        {
            _look.Update(battle, 1f / rate, (seat, isShown) =>
            {
                if (!isShown)
                    hidden.TryAdd(seat, battle.PhaseSeconds);
            });
            battle.Update(1f / rate, (float)(time += 1.0 / rate));
        }

        (int seat, double first) = Assert.Single(hidden);
        Assert.Equal(4, seat);
        Assert.InRange(first, Effect.BlinkStart, Effect.BlinkStart + 1.01 / rate);
    }

    [Fact]
    public void A_battle_opens_from_black_even_when_the_players_start_at_once()
    {
        var screen = new ScreenEffectService();
        using var look = new KnockOutLook(BattleValues.Rules, screen);
        var battle = new BattleFlow(BattleValues.Battle(1, 1), BattleValues.Rules);
        look.Open();
        Assert.Equal((255, SpriteBlendMode.Subtractive), (screen.R, screen.Blend));
        battle.Start();
        look.Update(battle, BattleValues.Rules.StartFadeSeconds / 2, (_, _) => { });
        Assert.InRange(screen.R, 127, 128);
        look.Update(battle, BattleValues.Rules.StartFadeSeconds / 2, (_, _) => { });
        Assert.False(screen.Active);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_screen_gets_black_after_the_last_knock_out(int rate)
    {
        var screen = new ScreenEffectService();
        using (var look = new KnockOutLook(BattleValues.Rules, screen))
        {
            var battle = new BattleFlow(BattleValues.Battle(1, 1), BattleValues.Rules);
            battle.Start();
            double time = 0;
            bool hasFallen = false;
            while (battle.Phase != BattlePhase.Finished || battle.PhaseSeconds < BattleValues.Rules.EndFadeSeconds / 2)
            {
                battle.Update(1f / rate, (float)(time += 1.0 / rate));
                look.Update(battle, 1f / rate, (_, _) => { });
                if (battle.Phase != BattlePhase.Fighting || hasFallen)
                    continue;
                hasFallen = true;
                battle.Receive(new FighterKnockedOut((float)time, 3));
            }

            Assert.Equal((true, SpriteBlendMode.Subtractive), (screen.Active, screen.Blend));
            Assert.InRange(screen.R, 127, 128 + 256 / (BattleValues.Rules.EndFadeSeconds * rate));
            battle.Update(BattleValues.Rules.EndFadeSeconds / 2, (float)time);
            look.Update(battle, 0, (_, _) => { });
            Assert.Equal(255, screen.R);
        }

        Assert.False(screen.Active);
    }
}
