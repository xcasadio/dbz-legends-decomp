using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class PlayerOrderSourceTests
{
    private readonly HashSet<string> _held = [], _pressed = [];
    private readonly PlayerOrderSource _source;

    public PlayerOrderSourceTests() => _source = new PlayerOrderSource(_held.Contains, _pressed.Contains, () => Vector3.UnitX);

    /// <summary>A frame where these actions are held; the new ones are pressed in it.</summary>
    private void Frame(params string[] held)
    {
        _pressed.Clear();
        _pressed.UnionWith(held.Except(_held));
        _held.Clear();
        _held.UnionWith(held);
        _source.Sample();
    }

    private FighterOrders Step() => _source.Read(default, 1f / 60);

    [Fact]
    public void Each_action_gives_its_order()
    {
        Frame();
        Assert.Equal(FighterOrders.None, Step());
        Frame("chase");
        Assert.Equal(new FlightOrders { Forward = true, ForwardPressed = true }, Step().Flight);
        Frame("distance");
        Assert.Equal(new FlightOrders { Back = true, BackPressed = true }, Step().Flight);
        Frame("charge");
        Assert.Equal(new FlightOrders { Power = true, PowerPressed = true }, Step().Flight);
        Frame("guard");
        Assert.Equal(new FighterOrders { Guard = true }, Step());
        Frame("ranged-attack");
        Assert.Equal(new FighterOrders { Shoot = true }, Step());
        // Alone, left and right do nothing.
        Frame("left", "right");
        Assert.Equal(FighterOrders.None, Step());
    }

    [Theory]
    [InlineData("dash-up", DashSide.Up)]
    [InlineData("dash-back", DashSide.Back)]
    [InlineData("dash-left", DashSide.Left)]
    [InlineData("dash-right", DashSide.Right)]
    public void Two_quick_presses_give_one_dash_to_the_next_step_only(string sequence, DashSide side)
    {
        Frame(sequence);
        Frame();
        Assert.Equal(new FlightOrders { Dash = side }, Step().Flight);
        Assert.Equal(FighterOrders.None, Step());
    }

    [Fact]
    public void Only_one_step_of_a_frame_gets_a_press()
    {
        Frame("charge");
        Assert.True(Step().Flight.PowerPressed);
        FlightOrders second = Step().Flight;
        Assert.True(second.Power);
        Assert.False(second.PowerPressed);
    }

    [Fact]
    public void A_press_waits_for_the_next_step()
    {
        // At 144 frames per second some frames have no step. The button is up again before the next one.
        Frame("chase");
        Frame();
        Frame();
        Assert.Equal(new FlightOrders { Forward = true, ForwardPressed = true }, Step().Flight);
        Assert.Equal(FighterOrders.None, Step());
    }

    [Fact]
    public void The_presses_made_before_the_fight_are_forgotten()
    {
        Frame("charge");
        Frame();
        _source.Clear();
        Assert.Equal(FighterOrders.None, Step());
    }
}
