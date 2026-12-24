using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using PsxFormats.Tests;
using Xunit;
using Xunit.Abstractions;

namespace DbzLegendsConverter.Tests;

/// <summary>Whole fights between fighters driven by the game, with the profiles of VS.EXE.</summary>
public class FighterAiBattleTests(ITestOutputHelper output)
{
    private const int Seed = 20261223;
    private const double LimitSeconds = 600, StepsPerSecond = 19.942;

    private static readonly FighterAiConstants Constants = FighterAiConstants.Read(GameData.File(ConverterInputs.VsExe));
    private static readonly FighterAiSettings Settings = FighterAiDataWriter.Settings(Constants, StepsPerSecond);
    private static readonly FighterAiVariants Variants = FighterAiDataWriter.Variants(Constants, StepsPerSecond);
    private static readonly FighterAiProfileTable Profiles = FighterAiDataWriter.Profiles(Constants);
    private static readonly FighterFlightTable Flights =
        BattleFlightDataWriter.Fighters(BattleFlightConstants.Read(GameData.File(ConverterInputs.VsExe)), VsExeConstants.Read(GameData.File(ConverterInputs.VsExe)));

    private static SimpleBattle Battle(int difficulty, int[] teams, int seed, int rate = 60) => new(teams, rate,
        (fighter, random) => new FighterAi(Settings, Variants, Profiles, difficulty, fighter, random),
        fighter => Flights.Fighters.Single(stats => stats.Number == fighter), Settings.RetaliationSeconds, seed);

    /// <summary>Every fighter of the game once or more, in teams drawn from the seed.</summary>
    private static IEnumerable<int[]> Teams(int teamSize, int seed)
    {
        int[] fighters = Enumerable.Range(1, BattleFlightConstants.FighterCount).ToArray();
        new Random(seed).Shuffle(fighters);
        int count = teamSize * 2;
        return fighters.Chunk(count).Select(teams => teams.Concat(fighters).Take(count).ToArray());
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0, 3)]
    [InlineData(1, 2)]
    [InlineData(1, 3)]
    [InlineData(2, 1)]
    [InlineData(2, 3)]
    public void Every_fighter_fights_until_one_team_is_defeated(int difficulty, int teamSize)
    {
        var actions = new HashSet<FighterAction>();
        var conditions = new HashSet<FighterCondition>();
        int seed = Seed;
        double time = 0;
        foreach (int[] teams in Teams(teamSize, Seed + difficulty))
        {
            string name = $"difficulty {difficulty}, seed {++seed}, teams {string.Join(',', teams)}";
            SimpleBattle battle = Battle(difficulty, teams, seed);
            try
            {
                while (!battle.IsOver && battle.Time < LimitSeconds)
                    battle.Update();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException($"After {battle.Time:0.00} s: {name}", exception);
            }

            Assert.True(battle.IsOver, $"Not finished: {name}");
            time += battle.Time;
            actions.UnionWith(battle.Actions.Keys);
            conditions.UnionWith(battle.Conditions.Keys);
        }

        output.WriteLine($"{time:0} s of fight");
        // Nothing the AI can do is missing. It never calls a teammate, and a dash is only a way to escape.
        Assert.Empty(Enum.GetValues<FighterAction>().Except(actions).Except([FighterAction.CallAssist, FighterAction.Dash]));
        Assert.Empty(Enum.GetValues<FighterCondition>().Except(conditions).Except([FighterCondition.Able]));
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_same_seed_gives_the_same_fight(int rate)
    {
        int[] teams = [1, 2, 3, 4, 5, 6];
        SimpleBattle first = Battle(1, teams, Seed, rate), second = Battle(1, teams, Seed, rate), other = Battle(1, teams, Seed + 1, rate);
        foreach (SimpleBattle battle in new[] { first, second, other })
        {
            while (!battle.IsOver && battle.Time < 60)
                battle.Update();
        }

        Assert.Equal(first.History, second.History);
        Assert.NotEqual(first.History, other.History);
    }
}
