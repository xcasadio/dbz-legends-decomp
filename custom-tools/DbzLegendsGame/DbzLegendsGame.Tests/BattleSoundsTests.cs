using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The sounds of a battle: one for each event, at every rate.</summary>
public sealed class BattleSoundsTests
{
    private const int Player = MeleeArena.Player, Rival = MeleeArena.Rival;

    public static TheoryData<int> Rates => new(FlightValues.Rates);

    private static HitLanded Landed(FighterAction attack) => new(0, Player, Rival, attack, FighterReaction.None, Vector3.Zero, 0);

    private static HitGuarded Guarded(FighterAction attack) => new(0, Player, Rival, attack, Vector3.Zero);

    private static List<string> Play(IEnumerable<IBattleEvent> happened)
    {
        List<string> played = [];
        GameplayEventBus events = new();
        using var sounds = new BattleSounds(events, played.Add, new Random(1));
        foreach (IBattleEvent battleEvent in happened)
            events.Publish(battleEvent);
        return played;
    }

    [Theory]
    [InlineData(FighterAction.Strike, "battle-cue-01")]
    [InlineData(FighterAction.LaunchUp, "battle-cue-05")]
    [InlineData(FighterAction.LaunchDown, "battle-cue-06")]
    [InlineData(FighterAction.LaunchForward, "battle-cue-07")]
    [InlineData(FighterAction.Shoot, "battle-cue-09")]
    public void A_blow_has_the_same_sound_guarded_or_not(FighterAction attack, string sound)
        => Assert.Equal([sound, sound], Play([Landed(attack), Guarded(attack)]));

    [Theory]
    [InlineData(FighterAction.RushForward)]
    [InlineData(FighterAction.RushClockwise)]
    [InlineData(FighterAction.RushCounterclockwise)]
    public void A_blow_of_a_rush_has_one_of_four_sounds(FighterAction rush)
        => Assert.Equal(["battle-cue-01", "battle-cue-02", "battle-cue-03", "battle-cue-04"],
            Play(Enumerable.Repeat(Landed(rush), 100)).Distinct().Order());

    [Fact]
    public void A_counter_and_a_launched_fighter_have_their_sounds()
        => Assert.Equal(["battle-cue-22", "battle-cue-15", "battle-cue-15", "battle-cue-16"], Play(
        [
            new HitCountered(0, Player, Rival, FighterAction.LaunchUp, Vector3.Zero),
            new ReactionStarted(0, Rival, FighterReaction.LaunchedUp),
            new ReactionStarted(0, Rival, FighterReaction.LaunchedDown),
            new ReactionStarted(0, Rival, FighterReaction.LaunchedAway),
            new ReactionStarted(0, Rival, FighterReaction.Stagger),
            new AttackStarted(0, Player, FighterAction.Strike, false),
        ]));

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_fight_makes_one_sound_for_each_blow(int rate)
    {
        MeleeArena arena = new(rate, 60);
        arena.Attack(Player, FighterAction.Strike);
        arena.Update();
        arena.RunUntilFree(Player);
        arena.RunUntilFree(Rival);
        Assert.Equal(["battle-cue-01"], Play(arena.Events));

        arena.Events.Clear();
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Update();
        arena.RunUntilFree(Player);
        Assert.Equal(["battle-cue-05", "battle-cue-15"], Play(arena.Events).Order());
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void An_animation_plays_each_shout_of_its_fighter_once(int rate)
    {
        using var world = new HeadlessWorld();
        var sprite = new AnimatedSpriteComponent();
        world.Add(new Entity { Name = "fighter", RootComponent = sprite });
        var data = new Animation2dData { Name = "launch", AnimationType = AnimationType.Once };
        data.Parts.Add(new Animation2dPartData { Id = "body" });
        var track = new Animation2dTrackData { TargetPartId = "body", Property = Animation2dTrackProperty.Position };
        track.PositionKeyframes.Add(new Animation2dVector2KeyframeData(1, Vector2.Zero));
        data.Tracks.Add(track);
        // The shout of a strike comes with its first picture.
        data.Events.Add(new AnimationEventAsset(0, "Voice0"));
        data.Events.Add(new AnimationEventAsset(0.2f, "Voice3"));
        data.Events.Add(new AnimationEventAsset(0.4f, "Cue13"));
        data.Events.Add(new AnimationEventAsset(0.5f, "Dust"));
        var animation = new Animation2d(data);
        sprite.AddAnimation(animation);

        List<string> played = [];
        using (var sounds = new BattleSounds(new GameplayEventBus(), played.Add, new Random(1)))
        {
            sounds.Add(sprite, MeleeValues.First);
            sprite.SetCurrentAnimation(animation, true);
            world.Run(2, rate);
            Assert.Equal(["fighter-bank-01-tone-1", "fighter-bank-01-tone-4", "battle-cue-13"], played);
        }

        sprite.SetCurrentAnimation(animation, true);
        world.Run(2, rate);
        Assert.Equal(3, played.Count);
    }
}
