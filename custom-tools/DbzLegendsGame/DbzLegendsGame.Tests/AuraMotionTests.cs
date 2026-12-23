using DbzLegendsGame.Battle;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class AuraMotionTests
{
    // One step of the game is 6 of these updates, so that a step falls on an update.
    private const int UpdatesPerStep = 6;

    private static readonly float Update = (float)(FlightValues.Step / UpdatesPerStep);

    private static AuraMotion Aura(int seed = 1) => new(KiAttackValues.Settings.Aura, KiAttackValues.First, new Random(seed));

    private static void Advance(AuraMotion aura, bool isLit, bool isMoving, int steps = 1)
    {
        for (int i = 0; i < steps * UpdatesPerStep; i++)
            aura.Update(isLit, isMoving, Update);
    }

    [Fact]
    public void The_upright_form_appears_with_the_pulse_of_the_game()
    {
        AuraMotion aura = Aura();
        aura.Update(true, false, 0);
        (int scale, int height, int speed, int heightSpeed) = (0x11F4, 0x11F4, 1000, 600);
        for (int step = 0; step < 12; step++)
        {
            Assert.Equal(AuraForm.Upright, aura.Form);
            Assert.Equal(1800 / 4096.0 * scale / 4096, aura.Width, 0.001);
            Assert.Equal(2200 / 4096.0 * height / 4096, aura.Length, 0.001);
            Assert.Equal((0.75f, 0f), (aura.Brightness, aura.TrailLength));

            Advance(aura, true, false);
            (speed, heightSpeed) = (speed - 300, heightSpeed - 300);
            scale = Math.Max(scale + speed, 4096);
            height = Math.Max(height + heightSpeed, 4096);
        }

        Assert.Equal(1800 / 4096.0, aura.Width, 0.00001);
    }

    [Fact]
    public void The_lying_form_appears_in_three_steps_then_its_trail_grows()
    {
        AuraMotion aura = Aura();
        aura.Update(true, true, 0);
        for (int step = 0; step < 14; step++)
        {
            // A little after the step: the steady form starts exactly on the fourth one.
            aura.Update(true, true, 0.0001f);
            double added = step < 3 ? 500 * (step + 1) : 0;
            double trail = step < 3 ? 0 : Math.Min(200 + 500 * (step - 3), 3000);

            Assert.Equal(AuraForm.Motion, aura.Form);
            Assert.Equal((2300 + added) / 4096, aura.Width, 0.005);
            Assert.Equal((3000 + added) / 4096, aura.Length, 0.005);
            Assert.Equal(step < 3 ? (0x60 + 0x20 * step) / 128.0 : 0.75, aura.Brightness, 0.01);
            Assert.Equal(trail / 4096, aura.TrailLength, 0.005);
            Advance(aura, true, true);
        }
    }

    [Theory]
    [InlineData(true, 2300, 400, 3000, 400)]
    [InlineData(false, 1800, -400, 2200, -200)]
    public void The_aura_fades_in_ten_steps(bool isMoving, int width, int widthStep, int length, int lengthStep)
    {
        AuraMotion aura = Aura();
        Advance(aura, true, isMoving, 40);
        aura.Update(false, isMoving, 0);
        for (int step = 0; step < 10; step++)
        {
            Assert.NotEqual(AuraForm.None, aura.Form);
            Assert.Equal(Math.Max(width + widthStep * (step + 1), 0) / 4096.0, aura.Width, 0.001);
            Assert.Equal(Math.Max(length + lengthStep * (step + 1), 0) / 4096.0, aura.Length, 0.001);
            Assert.Equal(Math.Max(0x70 - 0x10 * step, 0) / 128.0, aura.Brightness, 0.001);
            Assert.Equal(0, aura.TrailLength);
            Advance(aura, false, isMoving);
        }

        aura.Update(false, isMoving, 0.001f);
        Assert.Equal(AuraForm.None, aura.Form);
    }

    [Fact]
    public void A_change_of_movement_changes_the_form()
    {
        AuraMotion aura = Aura();
        Advance(aura, true, false, 20);
        aura.Update(true, true, 0);
        Assert.Equal((AuraForm.Motion, 30f), (aura.Form, aura.Shape.Height));
        aura.Update(true, false, 0);
        Assert.Equal((AuraForm.Upright, 20f), (aura.Form, aura.Shape.Height));
    }

    [Fact]
    public void An_attack_swells_the_upright_aura_within_the_limits_of_the_game()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            AuraMotion aura = Aura(seed);
            Advance(aura, true, false, 20);
            float steady = aura.Width;
            aura.Pulse();
            float largest = 0;
            for (int i = 0; i < 12 * UpdatesPerStep; i++)
            {
                aura.Update(true, false, Update);
                largest = Math.Max(largest, aura.Width / steady);
            }

            // 700 to 1299 per step, minus 300 at each step: 1.12 at least, 1.55 at most, between two steps of the game included.
            Assert.InRange(largest, 1.12f, 1.55f);
            Assert.Equal(steady, aura.Width);
        }

        AuraMotion moving = Aura();
        Advance(moving, true, true, 20);
        float width = moving.Width;
        moving.Pulse();
        Advance(moving, true, true);
        Assert.Equal(width, moving.Width);
    }

    [Fact]
    public void The_result_is_the_same_at_every_rate()
    {
        (float Turn, float Width, float Length)[] results = FlightValues.Rates.Select(rate =>
        {
            AuraMotion aura = Aura();
            aura.Update(true, false, 0);
            for (int i = 0; i < rate / 6; i++)
                aura.Update(true, false, 1f / rate);
            return (aura.TurnDegrees, aura.Width, aura.Length);
        }).ToArray();

        Assert.Equal(results[0].Turn / (FlightValues.Rates[0] / 6), 280.4 / 30, 0.01);
        // 1/6 s: 5, 10 and 24 updates.
        foreach ((float turn, float width, float length) in results.Skip(1))
        {
            Assert.Equal(results[0].Turn, turn, 0.01);
            Assert.Equal(results[0].Width, width, 0.0001);
            Assert.Equal(results[0].Length, length, 0.0001);
        }
    }
}
