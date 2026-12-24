using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class SuperSceneRulesTests
{
    // Part of the table of the game; the converter tests check that VS.EXE gives the same.
    private static readonly SuperSceneTable Table = new()
    {
        Scenes =
        [
            Scene(1, 500), Scene(2, 650), Scene(42, 600), Scene(43, 500), Scene(44, 550), Scene(49, 600), Scene(51, 350),
            Scene(52, 450), Scene(53, 550),
        ],
        Characters = [new(1, [1, 2]), new(2, [49, 1]), new(26, [42, 43, 44]), new(36, [32])],
        Groups = [new(36, 0, 51), new(36, 1, 52), new(36, 2, 53)],
        Bonuses = [new(1, 2, 5)],
        AttackerPlaces = [new(400, 0, 0), new(500, 0, 400), new(400, 0, -400)],
        TargetPlaces = [new(-400, 0, 0), new(-500, 0, -400), new(-400, 0, 400)],
    };

    private static SuperScene Scene(int number, int damage) => new(number, $"CH_{number:D2}", damage, "sequence-00");

    private static int[] Play(SuperSceneSelector selector, int character, int count, params int[] teammates)
        => Enumerable.Range(0, count).Select(_ => selector.Next(character, teammates).Number).ToArray();

    [Fact]
    public void A_character_plays_its_scenes_in_turn()
    {
        var selector = new SuperSceneSelector(Table);

        Assert.Equal([1, 2, 1], Play(selector, 1, 3));
        Assert.Equal([42, 43, 44, 42], Play(selector, 26, 4, 1, 2));
    }

    [Fact]
    public void The_turn_is_per_character_and_starts_again_with_each_battle()
    {
        var selector = new SuperSceneSelector(Table);

        Assert.Equal([1], Play(selector, 1, 1));
        Assert.Equal([49], Play(selector, 2, 1));
        Assert.Equal([2], Play(selector, 1, 1));
        Assert.Equal([1], Play(new SuperSceneSelector(Table), 1, 1));
    }

    [Theory]
    [InlineData(51)]
    [InlineData(51, 1)]
    [InlineData(51, 1, 36)]
    [InlineData(52, 36)]
    [InlineData(52, 36, 1)]
    [InlineData(53, 36, 36)]
    public void The_scene_of_the_character_36_depends_on_its_teammates(int scene, params int[] teammates)
        => Assert.Equal([scene, scene], Play(new SuperSceneSelector(Table), 36, 2, teammates));

    [Fact]
    public void A_character_without_scene_is_named()
        => Assert.Contains("39", Assert.Throws<KeyNotFoundException>(() => new SuperSceneSelector(Table).Next(39, [])).Message);

    [Theory]
    [InlineData(1, 1, 1100)]
    [InlineData(1, 2, 1095)]
    [InlineData(49, 2, 1000)]
    public void Only_the_target_loses_the_health_of_the_scene(int scene, int character, int left)
    {
        var fighters = new Fighters();
        new SuperSceneOutcome(Table, Table.SceneOf(scene), character, 0, 3, Fighters.All).Apply(fighters);

        Assert.Equal([1600, 1600, 1600, left, 1600, 1600], fighters.Health.Select(health => (int)health.Current));
    }

    [Fact]
    public void It_applies_once()
    {
        var fighters = new Fighters();
        var outcome = new SuperSceneOutcome(Table, Table.SceneOf(1), 1, 0, 3, Fighters.All);

        Assert.True(outcome.Apply(fighters));
        Assert.False(outcome.Apply(fighters));

        Assert.Equal(1100, fighters.Health[3].Current);
        Assert.Equal(6, fighters.Refilled.Count);
    }

    [Fact]
    public void A_weak_target_is_knocked_out_and_is_not_placed()
    {
        var fighters = new Fighters();
        fighters.Health[4].Drain(1300);
        int knockOuts = 0;
        fighters.Health[4].KnockedOut += () => knockOuts++;

        new SuperSceneOutcome(Table, Table.SceneOf(1), 1, 0, 4, Fighters.All).Apply(fighters);

        Assert.Equal((0f, 1), (fighters.Health[4].Current, knockOuts));
        Assert.DoesNotContain(4, fighters.Places.Keys);
        Assert.DoesNotContain(4, fighters.Refilled);
        // The first place stays empty.
        Assert.Equal((new Vector3(-500, 0, -400), new Vector3(-400, 0, 400)), (fighters.Places[3], fighters.Places[5]));
    }

    [Fact]
    public void The_leaders_take_the_first_places_and_the_teammates_follow_their_seats()
    {
        var fighters = new Fighters();
        new SuperSceneOutcome(Table, Table.SceneOf(1), 1, attacker: 4, target: 1, Fighters.All).Apply(fighters);

        Assert.Equal([1, 0, 2], Enumerable.Range(0, 3).Select(place => fighters.SeatAt(Table.TargetPlaces[place].ToVector3())));
        Assert.Equal([4, 3, 5], Enumerable.Range(0, 3).Select(place => fighters.SeatAt(Table.AttackerPlaces[place].ToVector3())));
        Assert.Equal(Fighters.All, fighters.Refilled.Order());
    }

    [Fact]
    public void A_duel_touches_nobody_else()
    {
        var fighters = new Fighters();
        new SuperSceneOutcome(Table, Table.SceneOf(1), 1, 0, 3, [0, 3]).Apply(fighters);

        Assert.Equal([0, 3], fighters.Places.Keys.Order());
        Assert.Equal([0, 3], fighters.Refilled.Order());
    }

    private sealed class Fighters : IBattleFighters
    {
        public static readonly int[] All = [0, 1, 2, 3, 4, 5];

        public FighterHealth[] Health { get; } = All.Select(_ => new FighterHealth(1600)).ToArray();
        public Dictionary<int, Vector3> Places { get; } = [];
        public List<int> Refilled { get; } = [];

        public int SeatAt(Vector3 place) => Places.Single(pair => pair.Value == place).Key;

        public FighterHealth HealthOf(int seat) => Health[seat];
        public void RefillKi(int seat) => Refilled.Add(seat);
        public void Place(int seat, Vector3 position) => Places.Add(seat, position);

        public float Time => throw new NotSupportedException();
        public FighterSnapshot StateOf(int seat) => throw new NotSupportedException();
        public void SetOrderSource(int seat, IFighterOrderSource source) => throw new NotSupportedException();
        public void SetSuspended(int seat, bool isSuspended) => throw new NotSupportedException();
        public bool CanChangeTarget(int seat) => throw new NotSupportedException();
        public void SetTarget(int seat, int target) => throw new NotSupportedException();
        public bool Assist(int seat, int target) => throw new NotSupportedException();
        public void ResetCombos() => throw new NotSupportedException();
    }
}
