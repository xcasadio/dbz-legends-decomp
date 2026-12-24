using CasaEngine.Framework.Gameplay;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class BattleDirectorTests
{
    [Fact]
    public void A_player_directs_the_active_fighter_only_and_the_AI_the_others()
    {
        using var battle = new Battle(BattleValues.Battle());
        battle.StartFight();
        battle.Update();
        Assert.Equal((0, 3), (battle.Player1.Seat, battle.Player2.Seat));

        battle.Flow.ChangeActive(BattleSide.Team1, 1);
        battle.Update();
        Assert.Equal((1, 3), (battle.Player1.Seat, battle.Player2.Seat));
        battle.Run(2);
        // The players press nothing: only the AI moves.
        Assert.Equal(battle.StartOf(3), battle.Fighters.StateOf(3).Position);
        Assert.NotEqual(battle.StartOf(0), battle.Fighters.StateOf(0).Position);
    }

    [Fact]
    public void Nobody_has_orders_before_the_fight()
    {
        using var battle = new Battle(BattleValues.Battle(second: BattleController.Ai));
        battle.Run(1);
        battle.Flow.Start();
        battle.Run(BattleValues.Rules.EnteringSeconds - 0.1);
        Assert.Null(battle.Player1.Seat);
        Assert.All(Enumerable.Range(0, 6), seat => Assert.Equal(battle.StartOf(seat), battle.Fighters.StateOf(seat).Position));
    }

    [Fact]
    public void The_target_a_player_chose_stays_when_its_fighter_is_not_active_any_more()
    {
        using var battle = new Battle(BattleValues.Battle(second: BattleController.Ai));
        battle.StartFight();
        battle.Flow.ChangeTarget(BattleSide.Team1, -1);
        battle.Run(0.1);
        Assert.Equal(5, battle.Fighters.StateOf(0).Target);
        battle.Flow.ChangeActive(BattleSide.Team1, 1);
        battle.Run(1);
        Assert.Equal(5, battle.Flow.Roster.TargetOf(0));
        Assert.Equal(5, battle.Fighters.StateOf(0).Target);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_super_attacks_take_the_health_until_a_team_is_out(int rate)
    {
        using var battle = new Battle(BattleValues.Battle(1, 2), rate);
        battle.StartFight();
        battle.Fill(BattleSide.Team1);
        battle.Update();
        Assert.Equal(BattlePhase.SuperAttack, battle.Flow.Phase);
        battle.Run(0.9);
        Assert.Equal(1600, battle.Fighters.HealthOf(3).Current);
        battle.Run(0.2);
        Assert.Equal((BattlePhase.Fighting, 1100f, 0f), (battle.Flow.Phase, battle.Fighters.HealthOf(3).Current, battle.Flow.Balance.Value));
        Assert.Equal(1600, battle.Fighters.HealthOf(4).Current);

        // 500 points each time: four attacks for a fighter.
        for (int i = 1; i < 4; i++)
        {
            Assert.Equal(3, battle.Fighters.StateOf(0).Target);
            battle.Fill(BattleSide.Team1);
            battle.Run(1.1);
        }

        Assert.Equal(BattlePhase.KnockOut, battle.Flow.Phase);
        battle.Run(BattleValues.Rules.KnockOutSeconds);
        Assert.Equal((4, 4), (battle.Flow.Roster.ActiveOf(BattleSide.Team2), battle.Fighters.StateOf(0).Target));
        Assert.Equal(4, battle.Player2.Seat);
        for (int i = 0; i < 4; i++)
        {
            Assert.Null(battle.Flow.Result);
            battle.Fill(BattleSide.Team1);
            battle.Run(1.1);
        }

        battle.Run(BattleValues.Rules.KnockOutSeconds);
        Assert.Equal((BattlePhase.Finished, BattleSide.Team1), (battle.Flow.Phase, battle.Flow.Result!.Winner));
    }

    [Fact]
    public void A_scene_that_is_shown_gives_its_result_when_it_is_over()
    {
        var stage = new Stage();
        using var battle = new Battle(BattleValues.Battle(1, 2), stage: stage);
        battle.StartFight();
        battle.Fill(BattleSide.Team1);
        battle.Run(5);
        Assert.Equal([(1, 0, 3)], stage.Started);
        Assert.Equal((BattlePhase.SuperAttack, 1600f), (battle.Flow.Phase, battle.Fighters.HealthOf(3).Current));

        stage.Finish();
        battle.Update();
        Assert.Equal((BattlePhase.Fighting, 1100f), (battle.Flow.Phase, battle.Fighters.HealthOf(3).Current));
        stage.Finish();
        Assert.Equal(1100, battle.Fighters.HealthOf(3).Current);
    }

    [Fact]
    public void Everyone_stops_at_once_during_a_super_attack()
    {
        using var battle = new Battle(BattleValues.Battle(first: BattleController.Ai, second: BattleController.Ai));
        battle.StartFight();
        battle.Run(1);
        battle.Fill(BattleSide.Team2);
        battle.Update();
        battle.Update();
        Vector3[] places = battle.Places();
        battle.Run(0.5);
        Assert.Equal(places, battle.Places());
        battle.Run(1);
        Assert.NotEqual(places, battle.Places());
    }

    [Fact]
    public void The_teammate_with_the_most_ki_answers_a_call()
    {
        using var battle = new Battle(BattleValues.Battle());
        battle.StartFight();
        battle.Update();
        battle.Fighters.Place(1, battle.StartOf(1));
        battle.Fighters.Place(2, battle.StartOf(2));
        battle.Fighters.EnergyOf(1).SetKi(9000);
        battle.Fighters.EnergyOf(2).SetKi(12000);
        battle.Events.Publish(new AssistRequested(battle.Fighters.Time, 0));
        Assert.True(battle.Fighters.StateOf(2).Status.IsAttacking);
        Assert.False(battle.Fighters.StateOf(1).Status.IsAttacking);
        Assert.Equal(battle.Fighters.StateOf(0).Target, battle.Fighters.StateOf(2).Target);
    }

    [Fact]
    public void A_battle_of_the_AI_alone_goes_on_for_minutes()
    {
        using var battle = new Battle(BattleValues.Battle(first: BattleController.Ai, second: BattleController.Ai));
        battle.StartFight();
        for (int i = 0; i < 40 && battle.Flow.Result is null; i++)
        {
            battle.Run(5);
            battle.Fill(i % 3 == 0 ? BattleSide.Team1 : BattleSide.Team2);
        }

        battle.Run(10);
        Assert.Equal(BattleSide.Team2, battle.Flow.Result!.Winner);
    }

    /// <summary>A whole battle without a world: the bodies never touch each other.</summary>
    private sealed class Battle : IBattleSpace, IDisposable
    {
        private readonly float _seconds;
        private readonly BattleDirector _director;
        private readonly Dictionary<int, Vector3> _starts = [];

        public Battle(BattleConfiguration configuration, int rate = 60, ISuperSceneStage? stage = null)
        {
            _seconds = 1f / rate;
            Flow = new BattleFlow(configuration, BattleValues.Rules);
            Fighters = new BattleFighters(FlightValues.Settings, MeleeValues.Settings, this, Events, new Random(1));
            for (int seat = 0; seat < BattleSeats.Count; seat++)
            {
                if (!Flow.Roster.IsPresent(seat))
                    continue;
                bool isTeam1 = seat < BattleSeats.TeamSize;
                Vector3 start = _starts[seat] = (isTeam1 ? BattleValues.Rules.Team1Places : BattleValues.Rules.Team2Places)[seat % BattleSeats.TeamSize].ToVector3();
                Fighters.Add(seat, new FighterSetup
                {
                    Flight = FlightValues.First, Melee = MeleeValues.First, Body = new ArenaBody(start), Orders = IdleOrderSource.Instance,
                    Target = Flow.Roster.TargetOf(seat), Health = 1600, Facing = isTeam1 ? -Vector3.UnitX : Vector3.UnitX,
                });
            }

            _director = new BattleDirector(Flow, Fighters, Events,
                [configuration.Team1.Controller == BattleController.Ai ? null : Player1, configuration.Team2.Controller == BattleController.Ai ? null : Player2],
                FighterAiValues.Everyone, Scenes, new Random(1), stage);
        }

        private static SuperSceneTable Scenes { get; } = new()
        {
            Scenes = [new(1, "CH_01", 500, "sequence-00")],
            Characters = [.. Enumerable.Range(1, 38).Select(number => new SuperSceneCharacter(number, [1]))],
            Groups = [], Bonuses = [],
            AttackerPlaces = [new(400, 0, 0), new(500, 0, 400), new(400, 0, -400)],
            TargetPlaces = [new(-400, 0, 0), new(-500, 0, -400), new(-400, 0, 400)],
        };

        public GameplayEventBus Events { get; } = new();
        public BattleFlow Flow { get; }
        public BattleFighters Fighters { get; }
        public Pad Player1 { get; } = new();
        public Pad Player2 { get; } = new();

        public Vector3 StartOf(int seat) => _starts[seat];

        public Vector3[] Places() => [.. _starts.Keys.Select(seat => Fighters.StateOf(seat).Position)];

        public void StartFight()
        {
            Flow.Start();
            Run(BattleValues.Rules.EnteringSeconds);
            Assert.Equal(BattlePhase.Fighting, Flow.Phase);
        }

        public void Fill(BattleSide side) => Events.Publish(new GaugeContributed(Fighters.Time, Flow.Roster.ActiveOf(side), 100000));

        public void Update() => _director.Update(_seconds);

        public void Run(double seconds)
        {
            for (int i = (int)Math.Ceiling(seconds / _seconds); i > 0; i--)
                Update();
        }

        public void Dispose() => _director.Dispose();

        bool IBattleSpace.Touches(int target, Vector3 from, Vector3 to) => false;

        int? IBattleSpace.FighterInWay(int mover, int ignored, Vector3 movement) => null;
    }

    /// <summary>A scene that lasts as long as the test wants.</summary>
    private sealed class Stage : ISuperSceneStage
    {
        public event Action? Finished;

        public List<(int Scene, int Attacker, int Target)> Started { get; } = [];

        public void Start(SuperScene scene, int attacker, int target) => Started.Add((scene.Number, attacker, target));

        public void Finish() => Finished?.Invoke();
    }

    /// <summary>A player that presses nothing.</summary>
    private sealed class Pad : IFighterOrderSource
    {
        /// <summary>The last fighter it directed.</summary>
        public int? Seat { get; private set; }

        public FighterOrders Read(in FighterView view, float seconds)
        {
            Seat = view.Self.Seat;
            return FighterOrders.None;
        }
    }
}
