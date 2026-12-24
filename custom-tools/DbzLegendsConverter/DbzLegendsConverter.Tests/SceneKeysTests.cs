using DbzLegendsConverter;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class SceneKeysTests
{
    private static IReadOnlyList<SceneKey> Reduce(params double[] values) => SceneKeys.Reduce(values.Select(static value => new[] { value }).ToArray(), 0.5);

    private static (int, double, bool)[] Of(IReadOnlyList<SceneKey> keys) => keys.Select(static key => (key.Step, key.Value[0], key.Holds)).ToArray();

    [Fact]
    public void A_value_that_never_changes_has_one_key() => Assert.Equal([(0, 7.0, true)], Of(Reduce(7, 7, 7, 7)));

    [Fact]
    public void A_straight_move_has_two_keys() => Assert.Equal([(0, 0.0, false), (4, 40.0, true)], Of(Reduce(0, 10, 20, 30, 40)));

    // The start and the end of a move are not jumps.
    [Fact]
    public void A_move_between_two_rests_keeps_its_corners() =>
        Assert.Equal([(0, 0.0, false), (2, 0.0, false), (5, 30.0, true)], Of(Reduce(0, 0, 0, 10, 20, 30, 30, 30)));

    [Fact]
    public void A_value_placed_again_jumps() => Assert.Equal([(0, 5.0, true), (3, 900.0, true)], Of(Reduce(5, 5, 5, 900, 900)));

    [Fact]
    public void A_blinking_value_jumps_at_each_step() =>
        Assert.Equal([(0, 0.0, true), (1, 255.0, true), (2, 0.0, true), (3, 255.0, true)], Of(Reduce(0, 255, 0, 255)));

    // Between two steps, a jump keeps the old value and a move goes on.
    [Fact]
    public void Keys_give_the_values_between_the_steps()
    {
        IReadOnlyList<SceneKey> keys = Reduce(0, 10, 20, 500, 500);

        Assert.Equal([5.0], SceneKeys.Evaluate(keys, 0.5));
        Assert.Equal([20.0], SceneKeys.Evaluate(keys, 2.9));
        Assert.Equal([500.0], SceneKeys.Evaluate(keys, 3));
        Assert.Equal([500.0], SceneKeys.Evaluate(keys, 100));
    }

    [Fact]
    public void Angles_go_through_the_end_of_a_turn() =>
        Assert.Equal([4000.0, 4100, 4200], SceneKeys.Unwrap([[4000], [4], [104]]).Select(static angle => angle[0]));
}
