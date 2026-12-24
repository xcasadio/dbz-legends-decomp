using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;
using Xunit;

namespace DbzLegendsGame.Tests;

public class GameSessionTests
{
    private static readonly BattleConfiguration Default = Battle(1);
    private readonly List<string> _worlds = [];
    private readonly GameSession _session;

    public GameSessionTests() => _session = new GameSession(Default, _worlds.Add);

    [Fact]
    public void ABattleStartsInItsArena()
    {
        for (int arena = 1; arena <= BattleConfiguration.ArenaCount; arena++)
        {
            _session.StartBattle(Battle(arena));
            _session.OnWorldLoaded();

            Assert.Equal(arena, _session.Configuration.Arena);
        }

        Assert.Equal(Enumerable.Range(1, 8).Select(BattleArenas.WorldPath), _worlds);
        Assert.Equal(8, _worlds.Distinct().Count());
    }

    [Fact]
    public void ABattleGivesItsResultThenTheSameBattleAgain()
    {
        BattleConfiguration configuration = Battle(6);
        _session.StartBattle(configuration);
        _session.OnWorldLoaded();
        _session.EndBattle(new BattleResult(BattleSide.Team2, configuration));
        _session.OnWorldLoaded();
        Assert.Equal(BattleSide.Team2, _session.LastResult!.Winner);

        _session.Rematch();

        Assert.Equal([BattleArenas.WorldPath(6), GameWorlds.BattleResult, BattleArenas.WorldPath(6)], _worlds);
        Assert.Equal(configuration, _session.Configuration);
        Assert.Null(_session.LastResult);
    }

    [Fact]
    public void RequestsDuringAWorldChangeAreIgnored()
    {
        _session.StartBattle(Battle(2));
        _session.StartBattle(Battle(3));
        _session.EndBattle(new BattleResult(BattleSide.Team1, Battle(3)));
        _session.ReturnToModeSelect();
        Assert.Equal([BattleArenas.WorldPath(2)], _worlds);
        Assert.Equal(2, _session.Configuration.Arena);
        Assert.Null(_session.LastResult);

        _session.OnWorldLoaded();
        _session.ReturnToModeSelect();
        _session.OnWorldLoaded();
        _session.ReturnToFighterSelect();

        Assert.Equal([BattleArenas.WorldPath(2), GameWorlds.ModeSelect, GameWorlds.VsSelect], _worlds);
    }

    [Fact]
    public void ARefusedWorldLeavesTheSessionAsItWas()
    {
        var session = new GameSession(Default, _ => throw new InvalidOperationException("asleep"));

        Assert.Throws<InvalidOperationException>(() => session.StartBattle(Battle(2)));
        Assert.Throws<InvalidOperationException>(() => session.StartBattle(Battle(2)));
        Assert.Same(Default, session.Configuration);
    }

    [Fact]
    public void ASessionWithoutAGameCannotChangeWorld()
        => Assert.Throws<InvalidOperationException>(new GameSession(Default).ReturnToModeSelect);

    [Fact]
    public void TheChoiceOfThePlayersIsKept()
    {
        Assert.Null(_session.LastMode);
        Assert.Equal(new int[6], _session.Places);
        int[] places = [1, 0, 4, 9, 0, 0];

        _session.RememberChoice(VsMode.AiVsAi, places);
        places[0] = 2;

        Assert.Equal(VsMode.AiVsAi, _session.LastMode);
        Assert.Equal([1, 0, 4, 9, 0, 0], _session.Places);
        Assert.Throws<ArgumentException>(() => _session.RememberChoice(VsMode.AiVsAi, [1]));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void AnUnknownArenaHasNoWorld(int arena) => Assert.Throws<ArgumentOutOfRangeException>(() => BattleArenas.WorldPath(arena));

    private static BattleConfiguration Battle(int arena)
        => VsBattleTests.At(VsBattle.Create(VsMode.PlayerVsAi, [1, 2, 3, 4, 5, 6], BattleDifficulty.Normal, new Random(1)), arena);
}
