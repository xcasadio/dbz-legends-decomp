using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using PsxFormats.Tests;
using Xunit;
using static DbzLegendsConverter.Tests.OriginalFighterAi;

namespace DbzLegendsConverter.Tests;

/// <summary>The rules of the fighters driven by the game choose as often as the original game, with the same tables.</summary>
public class FighterAiFidelityTests
{
    private const int Draws = 40_000;
    private const double StepsPerSecond = 19.942;

    // Four standard deviations of the difference of two samples, and the draw of the game out of 101.
    private static readonly double Tolerance = 4 * Math.Sqrt(2 * 0.25 / Draws) + 0.01;

    private static readonly FighterAiConstants Constants = FighterAiConstants.Read(GameData.File(ConverterInputs.VsExe));
    private static readonly FighterAiVariants Variants = FighterAiDataWriter.Variants(Constants, StepsPerSecond);
    private static readonly FighterAiSettings Settings = FighterAiDataWriter.Settings(Constants, StepsPerSecond);

    /// <summary>The six variants, then the alert habits.</summary>
    public static TheoryData<int> Habits => new(Enumerable.Range(0, FighterAiConstants.VariantCount + 1));

    private static (FighterAiHabits Habits, OriginalFighterAi Original) Of(int variant)
    {
        bool isAlert = variant == FighterAiConstants.VariantCount;
        FighterAiHabits habits = isAlert ? Variants.Alert : Variants.Of(new FighterAiProfile
        {
            Difficulty = 0, Fighter = 1, Defense = variant, Reaction = variant, Aura = variant, Near = variant, Medium = variant,
            Far = variant, VeryFar = variant, Combo = variant, FollowUp = variant,
        });
        IReadOnlyList<byte[]> rows = isAlert ? Constants.Alert : Constants.Variants.Select(table => table[variant]).ToArray();
        return (habits, new OriginalFighterAi(rows, new Random(variant)));
    }

    private static FighterAiRules Rules(int seed) => new(Settings, new Random(seed + 1000));

    private static int CommandOf(FighterAction? action) => action switch
    {
        null => Nothing,
        FighterAction.Forward => Forward,
        FighterAction.Back => Back,
        FighterAction.Guard => Guard,
        FighterAction.Charge => Charge,
        FighterAction.Strike => Strike,
        FighterAction.Shoot => Shot,
        FighterAction.LaunchUp => LaunchUp,
        FighterAction.LaunchDown => LaunchDown,
        FighterAction.LaunchForward => LaunchForward,
        FighterAction.RushForward => RushForward,
        FighterAction.RushClockwise => RushClockwise,
        FighterAction.RushCounterclockwise => RushCounterclockwise,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Not a choice of the game."),
    };

    private static void SameFrequencies<T>(string situation, Func<T> original, Func<T> remake) where T : notnull
    {
        Dictionary<T, int> expected = Enumerable.Range(0, Draws).CountBy(_ => original()).ToDictionary();
        Dictionary<T, int> actual = Enumerable.Range(0, Draws).CountBy(_ => remake()).ToDictionary();
        foreach (T choice in expected.Keys.Union(actual.Keys))
        {
            double game = expected.GetValueOrDefault(choice) / (double)Draws, ours = actual.GetValueOrDefault(choice) / (double)Draws;
            Assert.True(Math.Abs(game - ours) <= Tolerance, $"{situation}: {choice} is {ours:P1} of the choices, {game:P1} in the game.");
        }
    }

    [Theory]
    [MemberData(nameof(Habits))]
    public void A_free_fighter_chooses_as_in_the_game(int variant)
    {
        (FighterAiHabits habits, OriginalFighterAi original) = Of(variant);
        FighterAiRules rules = Rules(variant);
        foreach (int distance in new[] { 0, 47, 48, 95, 96, 511, 512, 900 })
        foreach (int heightGap in new[] { 0, 24, 25 })
        foreach (int ki in new[] { 15, 40, 70, 120, 160 })
        foreach ((bool isActing, bool isExhausted) in new[] { (false, false), (true, false), (false, true) })
        {
            // Far away, only the ki and the distance matter.
            if (distance >= 96 && (heightGap > 0 || isActing || isExhausted))
                continue;
            var target = new FighterStatus(isActing ? FighterAction.Strike : FighterAction.Stay, isExhausted ? FighterCondition.Exhausted : FighterCondition.Able, 0);
            var situation = new FighterAiSituation { Self = default, Target = target, Distance = distance, HeightGap = heightGap, Ki = ki * 100 };
            SameFrequencies($"distance {distance}, height {heightGap}, ki {ki}00, acting {isActing}, exhausted {isExhausted}",
                () => original.Act(distance, heightGap, ki, isActing, isExhausted),
                () =>
                {
                    FighterAiChoice choice = rules.Act(habits, situation);
                    int command = choice is { Action: null, IsHesitation: false } ? Idle : CommandOf(choice.Action);
                    return (command, choice.LightsAura, choice.IsRetreat);
                });
        }
    }

    [Theory]
    [MemberData(nameof(Habits))]
    public void Combos_go_on_as_in_the_game(int variant)
    {
        (FighterAiHabits habits, OriginalFighterAi original) = Of(variant);
        FighterAiRules rules = Rules(variant);

        SameFrequencies("rush after a strike", original.RushAfterStrike, () => CommandOf(rules.RushAfterStrike(habits.Near)));
        foreach (int length in new[] { 0, 1, 2, 5, 8, 9, 10, 30 })
            SameFrequencies($"combo of {length}", () => original.GoesOn(length), () => rules.GoesOn(habits, length));
        for (FighterAction previous = FighterAction.LaunchUp; previous <= FighterAction.RushCounterclockwise; previous++)
            SameFrequencies($"after {previous}", () => original.FollowUp(CommandOf(previous)), () => CommandOf(rules.FollowUp(habits.FollowUps, previous)));
    }

    // One draw instead of one for each step.
    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(15)]
    public void The_delay_of_the_follow_up_has_the_spread_of_the_game(int elapsedSteps)
    {
        OriginalFighterAi original = Of(0).Original;
        FighterAiRules rules = Rules(0);
        double[] game = Enumerable.Range(0, Draws).Select(_ => original.FollowUpSteps(elapsedSteps) / StepsPerSecond).ToArray();
        double[] ours = Enumerable.Range(0, Draws).Select(_ => (double)rules.FollowUpTime((float)(elapsedSteps / StepsPerSecond))).ToArray();

        Assert.Equal(game.Average(), ours.Average(), 0.03);
        for (int steps = elapsedSteps + 1; steps < 40; steps++)
        {
            // Between two steps of the game, which can only answer at a step: ours is at most one step away.
            double moment = (steps - 0.5) / StepsPerSecond;
            double Over(double[] delays, double time) => delays.Count(delay => delay < time) / (double)Draws;
            Assert.InRange(Over(ours, moment), Over(game, moment - 1 / StepsPerSecond) - 0.02, Over(game, moment + 1 / StepsPerSecond) + 0.02);
        }
    }

    [Fact]
    public void The_side_of_an_evasion_is_one_of_three()
    {
        FighterAiRules rules = Rules(0);

        Dictionary<DashSide, int> sides = Enumerable.Range(0, Draws).CountBy(_ => rules.EvasionSide()).ToDictionary();

        Assert.Equal([DashSide.Up, DashSide.Left, DashSide.Right], sides.Keys.Order());
        Assert.All(sides.Values, count => Assert.Equal(1 / 3.0, count / (double)Draws, 0.02));
    }
}
