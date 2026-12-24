using CasaEngine.Framework.Gameplay;
using DbzLegendsGame.Battle.Hud;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The places of the display, against those the functions of VS.EXE give.</summary>
public class BattleHudLayoutTests
{
    [Fact]
    public void The_panels_have_the_places_of_the_table_of_the_game()
    {
        Assert.Equal(new[] { new Vector2(10, 50), new Vector2(10, 90), new Vector2(10, 130) },
            Enumerable.Range(0, BattleHudLayout.PanelsPerTeam).Select(row => BattleHudLayout.PanelPoint(true, row)));
        Assert.Equal(new Vector2(-140, 80), BattleHudLayout.PanelPoint(false, 1));
    }

    [Fact]
    public void A_panel_keeps_no_height_in_the_middle_of_its_turn()
    {
        Assert.Equal((1f, 0.5f, 0f, 0.5f, 1f), (BattleHudLayout.TurnHeight(0), BattleHudLayout.TurnHeight(0.25f), BattleHudLayout.TurnHeight(0.5f),
            BattleHudLayout.TurnHeight(0.75f), BattleHudLayout.TurnHeight(1)));
        BattleHudLayout.PanelParts large = BattleHudLayout.Large;
        // The lower edge of the panel goes to its middle, and the target with it.
        Assert.Equal(12, large.Target.Y + large.Target.Height);
        Assert.Equal(0, BattleHudLayout.TargetPlace(large, 0).Y + large.Target.Height);
    }

    // The capture of the game with a record of 2: the letters from 16 to 138, the number from 272 to 313.
    [Fact]
    public void The_banner_stops_where_the_game_shows_it()
    {
        Assert.Equal(16, BattleHudLayout.LetterX(0, 1), 0.01f);
        Assert.InRange(BattleHudLayout.LetterX(8, 1) + BattleHudLayout.LetterSize, 137, 140);
        (HudPlace tens, HudPlace units) = BattleHudLayout.RecordDigits(1, 1);
        Assert.InRange(units.X + BattleHudLayout.SideWidth, 272, 273);
        Assert.InRange(units.X + units.Width + BattleHudLayout.SideWidth, 312, 314);
        Assert.Equal((160f, 32f), (units.Y, units.Height));
        Assert.True(tens.X < units.X);
    }

    [Fact]
    public void The_banner_starts_out_of_the_screen_on_both_sides()
    {
        Assert.All(Enumerable.Range(0, 9), letter => Assert.Equal(-32, BattleHudLayout.LetterX(letter, 0), 0.01f));
        Assert.True(BattleHudLayout.RecordDigits(0, 0).Tens.X >= BattleHudLayout.SideWidth);
    }

    [Fact]
    public void A_new_number_takes_the_place_the_old_one_leaves()
    {
        var place = new HudPlace(98, -19, 40, 32);
        (HudPlace old, HudPlace @new) = BattleHudLayout.NumberChange(place, place, 0.25f);

        Assert.Equal((98f, 30f), (old.X, old.Width));
        Assert.Equal((128f, 10f), (@new.X, @new.Width));
        Assert.Equal(place, BattleHudLayout.NumberChange(place, place, 1).New);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(144)]
    public void A_move_lasts_the_same_time_at_every_rate(int rate)
    {
        float value = 0;
        int frames = 0;
        for (; value < 1; frames++)
            value = BattleHudLayout.Advance(value, true, 1f / rate, BattleHudLayout.MoveSeconds);
        Assert.InRange(frames / (float)rate, 0.4f - 1f / rate, 0.4f + 1.5f / rate);
    }

    private sealed class ModeWithoutDisplay : GameplayMode;

    [Fact]
    public void A_mode_without_a_display_is_named_in_the_error()
    {
        Assert.Contains(nameof(ModeWithoutDisplay), Assert.Throws<InvalidOperationException>(() => BattleHudScreen.ModelOf(new ModeWithoutDisplay())).Message);
        Assert.Contains("before", Assert.Throws<InvalidOperationException>(() => BattleHudScreen.ModelOf(new DbzLegendsGame.Battle.HudTrialMode())).Message);
        Assert.Throws<InvalidOperationException>(() => BattleHudScreen.ModelOf(null));
    }
}
