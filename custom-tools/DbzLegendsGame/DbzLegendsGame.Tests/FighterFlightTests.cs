using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The trajectories measured in the emulator on 2026-12-23 (openspec/changes/add-battle-flight, design.md).</summary>
public sealed class FighterFlightTests
{
    private static readonly FlightOrders Nothing = default;
    private static readonly FlightOrders Forward = new() { Forward = true };
    private static readonly FlightOrders Back = new() { Back = true };
    private static readonly FlightOrders Power = new() { Power = true };
    private static readonly FlightOrders PressPower = new() { Power = true, PowerPressed = true };

    public static TheoryData<int> Rates => new(FlightValues.Rates);

    private static FlightOrders DashTo(DashSide side) => new() { Dash = side };

    private static void Near(Vector3 expected, Vector3 actual, float tolerance)
        => Assert.True(Vector3.Distance(expected, actual) <= tolerance, $"{actual} is not within {tolerance} of {expected}.");

    // ---- Forward ----

    [Theory]
    [MemberData(nameof(Rates))]
    public void Forward_crosses_the_arena_in_1_2_seconds_and_stops_before_the_opponent(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-400, 0, 0), new Vector3(400, 0, 0));

        double seconds = body.RunState(Forward, Forward);

        Assert.InRange(seconds, 1.1, 1.3);
        Assert.Equal(FlightState.Idle, body.Flight.State);
        Near(new Vector3(375, 0, 0), body.Position, 0.1f);
        body.Hold(Forward, 0.5);
        Near(new Vector3(375, 0, 0), body.Position, 0.1f);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Forward_goes_down_to_the_opponent(int rate)
    {
        // The game rounds its angles: (280, 0, 283).
        var body = new FlyingBody(rate, new Vector3(-400, 600, 300), new Vector3(300, 0, -300));

        body.RunState(Forward, Forward);

        Near(new Vector3(280, 0, -283), body.Position, 2);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void From_rest_half_a_second_of_flight_is_283_units(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-400, 0, 0), new Vector3(400, 0, 0));

        body.Hold(Forward, 0.5);

        Assert.InRange(body.Position.X + 400, 283 - 25, 283 + 25);
        Assert.Equal(737.9 * (0.5 - 0.1128), body.Position.X + 400, 737.9 * 0.5 * 0.01);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_flight_stops_at_once_and_the_fighter_stays_in_the_air(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-400, 600, 0), new Vector3(400, 600, 0));
        body.Hold(Forward, 0.5);
        Vector3 released = body.Position;

        body.Hold(Nothing, 1);

        Assert.Equal((released, FlightState.Idle), (body.Position, body.Flight.State));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_aura_makes_the_flight_1_5_times_faster(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-400, 0, 0), new Vector3(400, 0, 0), aura: true);
        body.Hold(Forward, 0.3);
        (float start, double time) = (body.Position.X, body.Time);

        body.Hold(Forward, 0.2);

        Assert.Equal(1.5 * 737.9, (body.Position.X - start) / (body.Time - time), 1.0);
    }

    [Fact]
    public void Forward_waits_under_an_opponent_then_follows_it()
    {
        var body = new FlyingBody(60, new Vector3(-25, 0, 0), new Vector3(0, 0, 0));
        body.Update(Forward);
        Assert.Equal(FlightState.Idle, body.Flight.State);

        body.Opponent = new Vector3(100, 0, 0);
        body.Update(Forward);

        Assert.Equal(FlightState.Forward, body.Flight.State);
    }

    [Fact]
    public void A_fighter_just_above_the_opponent_keeps_its_direction()
    {
        var body = new FlyingBody(60, new Vector3(0, 300, 0), Vector3.Zero);

        body.RunState(Forward, Forward);

        Assert.Equal(Vector3.UnitX, body.Flight.Facing);
        Near(new Vector3(-25, 0, 0), body.Position, 0.1f);
    }

    // ---- Back ----

    [Theory]
    [MemberData(nameof(Rates))]
    public void Back_keeps_the_height_and_ends_at_the_limit(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-50, 300, 0), new Vector3(50, 0, 0));

        double seconds = body.RunState(Back, Back);

        // 430 units at 698 per second, after the acceleration.
        Assert.InRange(seconds, 0.72, 0.80);
        Assert.Equal(new Vector3(-480, 300, 0), body.Position);
        Assert.Equal(Vector3.UnitX, body.Flight.Facing);
        body.Hold(Back, 0.5);
        Assert.Equal(FlightState.Idle, body.Flight.State);
    }

    // The game refuses the whole step and stops at 435: an accepted difference.
    [Theory]
    [MemberData(nameof(Rates))]
    public void Back_with_the_aura_reaches_the_limit(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-50, 300, 0), new Vector3(50, 0, 0), aura: true);

        body.RunState(Back, Back);

        Assert.Equal(new Vector3(-480, 300, 0), body.Position);
    }

    [Fact]
    public void Back_starts_again_with_a_new_order()
    {
        var body = new FlyingBody(60, new Vector3(-470, 0, 0), Vector3.Zero);
        body.RunState(Back, Back);

        body.Opponent = new Vector3(-480, 0, 480);
        body.Update(Back);
        Assert.Equal(FlightState.Idle, body.Flight.State);
        body.Update(Nothing);
        body.Update(Back);

        Assert.Equal(FlightState.Back, body.Flight.State);
    }

    [Fact]
    public void Back_slides_along_a_limit()
    {
        var body = new FlyingBody(60, new Vector3(-470, 0, 0), new Vector3(-300, 0, 170));

        body.Hold(Back, 0.4);

        Assert.Equal(FlightState.Back, body.Flight.State);
        Assert.Equal(-480, body.Position.X);
        Assert.True(body.Position.Z < -50);
    }

    // ---- Dash ----

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_dash_up_climbs_750_units(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-187, 0, 0), new Vector3(200, 0, 0), aura: true);

        double seconds = body.RunState(DashTo(DashSide.Up));

        Assert.InRange(seconds, 0.752 - 0.001, 0.752 + 1.0 / rate);
        Near(new Vector3(-187, 750, 0), body.Position, 7.5f);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_dash_back_goes_away_and_up(int rate)
    {
        var body = new FlyingBody(rate, Vector3.Zero, new Vector3(100, 0, 0), aura: true, hasLimits: false);

        body.RunState(DashTo(DashSide.Back));

        Near(new Vector3(-530, 530, 0), body.Position, 26);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_dash_ends_at_the_ceiling(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-213, 600, 0), new Vector3(200, 600, 0), aura: true);

        double seconds = body.RunState(DashTo(DashSide.Up));

        Assert.InRange(seconds, 0.168, 0.168 + 2.0 / rate);
        Assert.Equal(768, body.Position.Y);
    }

    // Distances of the rule of the game; the one of 120 was measured: 347.
    [Theory]
    [InlineData(50, 326)]
    [InlineData(120, 347)]
    [InlineData(400, 516)]
    [InlineData(800, 864)]
    public void A_dash_to_the_side_goes_away_from_the_opponent(int start, int end)
    {
        foreach (int rate in FlightValues.Rates)
        {
            var body = new FlyingBody(rate, new Vector3(-start / 2f, 300, 0), new Vector3(start / 2f, 300, 0), aura: true, hasLimits: false);

            body.RunState(DashTo(DashSide.Right));

            Assert.InRange(body.OpponentDistance, end * 0.99, end * 1.01);
            Assert.Equal(300, body.Position.Y);
        }
    }

    // The place after each of the 15 steps, x and z. The game moves by 50 units per step: the curve stays within half of it.
    private static readonly (int X, int Z)[] MeasuredDashToTheRight =
    [
        (-60, 50), (-60, 100), (-41, 147), (-10, 186), (31, 215), (77, 233), (126, 240), (175, 237),
        (223, 224), (267, 203), (307, 174), (342, 139), (370, 99), (392, 55), (407, 8),
    ];

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_dash_to_the_right_follows_the_measured_curve(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-60, 300, 0), new Vector3(60, 300, 0), aura: true, hasLimits: false);
        var places = new List<(double Time, Vector3 Position)> { (0, body.Position) };
        for (int i = 0; i <= rate; i++)
        {
            body.Update(i == 0 ? DashTo(DashSide.Right) : Nothing);
            places.Add((body.Time, body.Position));
        }

        for (int step = 1; step <= MeasuredDashToTheRight.Length; step++)
        {
            double time = step * FlightValues.Step;
            int next = places.FindIndex(place => place.Time >= time);
            (double before, Vector3 from) = places[next - 1];
            Vector3 place = Vector3.Lerp(from, places[next].Position, (float)((time - before) / (places[next].Time - before)));
            (int x, int z) = MeasuredDashToTheRight[step - 1];
            Near(new Vector3(x, 300, z), place, 25);
        }

        Assert.InRange(body.OpponentDistance, 347 * 0.99, 347 * 1.01);
    }

    // With y up and x to the right of the picture, the viewer is on the side of the positive z.
    [Theory]
    [InlineData(-60, DashSide.Right, 1)]
    [InlineData(-60, DashSide.Left, -1)]
    [InlineData(60, DashSide.Right, -1)]
    [InlineData(60, DashSide.Left, 1)]
    public void The_sides_are_those_of_the_fighter(int x, DashSide side, int expectedZ)
    {
        var body = new FlyingBody(60, new Vector3(x, 0, 0), new Vector3(-x, 0, 0), aura: true);

        body.Update(DashTo(side));

        Assert.Equal(expectedZ, Math.Sign(body.Position.Z));
        Assert.Equal(x, body.Position.X, 1.0f);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_dash_to_the_side_stays_in_the_arena(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-200, 300, 0), new Vector3(200, 300, 0), aura: true);

        double seconds = body.RunState(DashTo(DashSide.Right));

        Assert.True(seconds <= 0.752 + 1.0 / rate);
        Assert.InRange(body.Position.Z, 400, 480);
    }

    [Fact]
    public void Without_the_aura_nor_the_ki_button_there_is_no_dash()
    {
        var body = new FlyingBody(60, new Vector3(-60, 0, 0), new Vector3(60, 0, 0));

        body.Update(DashTo(DashSide.Right));

        Assert.Equal((FlightState.Idle, false), (body.Flight.State, body.Flight.Energy.HasAura));
    }

    [Fact]
    public void A_dash_during_the_charge_lights_the_aura()
    {
        var body = new FlyingBody(60, new Vector3(-60, 0, 0), new Vector3(60, 0, 0));
        body.Update(PressPower);
        Assert.Equal(FlightState.Charge, body.Flight.State);

        body.Update(Power with { Dash = DashSide.Right });

        Assert.Equal((FlightState.Dash, FlightState.Charge, true), (body.Flight.State, body.Flight.PreviousState, body.Flight.Energy.HasAura));
    }

    [Fact]
    public void Putting_the_aura_out_ends_the_dash()
    {
        var body = new FlyingBody(60, new Vector3(-60, 0, 0), new Vector3(60, 0, 0), aura: true);
        body.Update(DashTo(DashSide.Up));

        body.Update(PressPower);

        Assert.Equal((FlightState.Charge, false), (body.Flight.State, body.Flight.Energy.HasAura));
    }

    [Fact]
    public void An_order_during_a_dash_waits_for_its_end()
    {
        var body = new FlyingBody(60, new Vector3(-400, 0, 0), new Vector3(400, 0, 0), aura: true, hasLimits: false);

        double seconds = body.RunState(DashTo(DashSide.Up), Forward);

        Assert.InRange(seconds, 0.75, 0.77);
        Assert.Equal(FlightState.Forward, body.Flight.State);
    }

    [Fact]
    public void A_dash_can_follow_another_one()
    {
        var body = new FlyingBody(60, new Vector3(-400, 0, 0), new Vector3(400, 0, 0), aura: true, hasLimits: false);

        for (int i = 0; i < 92; i++)
            body.Update(DashTo(DashSide.Up));

        Assert.Equal(FlightState.Dash, body.Flight.State);
        Near(new Vector3(-400, 1500, 0), body.Position, 15);
    }

    // ---- Aura, charge and exhaustion ----

    [Fact]
    public void The_ki_button_with_a_direction_lights_the_aura_and_the_next_press_puts_it_out()
    {
        var body = new FlyingBody(60, new Vector3(-400, 0, 0), new Vector3(400, 0, 0));
        body.Update(PressPower);
        body.Update(Power with { Forward = true, ForwardPressed = true });
        Assert.Equal((FlightState.Forward, true), (body.Flight.State, body.Flight.Energy.HasAura));

        body.Update(Nothing);
        Assert.True(body.Flight.Energy.HasAura);

        body.Update(PressPower);
        Assert.False(body.Flight.Energy.HasAura);
        body.Update(Power);
        Assert.Equal((FlightState.Charge, false), (body.Flight.State, body.Flight.Energy.HasAura));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_ki_button_lights_the_aura_during_a_flight_only(bool flying)
    {
        var body = new FlyingBody(60, new Vector3(-400, 0, 0), new Vector3(400, 0, 0));
        FlightOrders held = flying ? Back : Nothing;
        body.Update(held);

        body.Update(held with { Power = true, PowerPressed = true });

        Assert.Equal(flying, body.Flight.Energy.HasAura);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_charge_stays_in_place(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-400, 200, 0), new Vector3(400, 0, 0));
        body.Flight.Energy.SetKi(8000);

        body.Hold(Power, 1.4);

        Assert.Equal((FlightState.Charge, 16000f), (body.Flight.State, body.Flight.Energy.Ki));
        Assert.Equal(new Vector3(-400, 200, 0), body.Position);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void An_exhausted_fighter_ignores_the_orders_for_3_06_seconds(int rate)
    {
        var body = new FlyingBody(rate, new Vector3(-400, 0, 0), new Vector3(400, 0, 0), aura: true);
        body.Flight.Energy.SetKi(420);
        while (!body.Flight.Energy.IsExhausted)
            body.Update(Forward);
        Vector3 stopped = body.Position;

        FlightOrders everything = PressPower with { Forward = true, ForwardPressed = true, Dash = DashSide.Up };
        body.Hold(everything, 3);
        Assert.Equal((FlightState.Exhausted, stopped, false), (body.Flight.State, body.Position, body.Flight.Energy.HasAura));

        body.Hold(Forward, 0.06 + 2.0 / rate);
        Assert.Equal((FlightState.Forward, FlightState.Exhausted), (body.Flight.State, body.Flight.PreviousState));
        Assert.Equal(400, body.Flight.Energy.Ki);
        Assert.True(body.Position.X > stopped.X);
    }
}
