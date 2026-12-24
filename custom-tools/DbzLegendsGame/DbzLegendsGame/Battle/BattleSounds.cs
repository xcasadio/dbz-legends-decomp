using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>Plays the sounds of a battle: the blows from its events, the shouts of the fighters from their animations.</summary>
public sealed class BattleSounds : IGameplayEventListener, IDisposable
{
    private readonly GameplayEventBus _events;
    private readonly Action<string> _play;
    private readonly Random _random;
    private readonly List<(AnimatedSpriteComponent Sprite, EventHandler<AnimationEventAsset> Listener)> _fighters = [];

    /// <param name="play">Plays a sound of the catalog by its name; see <see cref="BattleSoundBank"/>.</param>
    public BattleSounds(GameplayEventBus events, Action<string> play, Random random)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(play);
        ArgumentNullException.ThrowIfNull(random);
        _events = events;
        _play = play;
        _random = random;
        events.Register(this);
    }

    /// <summary>The sounds a battle can ask for with these fighters, to load them before it starts.</summary>
    public static IEnumerable<string> NamesOf(IEnumerable<FighterMeleeStats> fighters)
        => BattleCues.All.Select(BattleCues.SoundName)
            .Concat(fighters.SelectMany(fighter => FighterMeleeStats.VoiceNumbers.Select(fighter.VoiceSoundName).OfType<string>()))
            .Distinct();

    /// <summary>Listens to the animations of a fighter.</summary>
    public void Add(AnimatedSpriteComponent sprite, FighterMeleeStats fighter)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        ArgumentNullException.ThrowIfNull(fighter);
        EventHandler<AnimationEventAsset> listener = (_, animationEvent) => OnAnimationEvent(fighter, animationEvent.EventName);
        sprite.AnimationEventTriggered += listener;
        _fighters.Add((sprite, listener));
    }

    public void OnGameplayEvent(IGameplayEvent gameplayEvent)
    {
        if (gameplayEvent is IBattleEvent battleEvent && BattleCues.Of(battleEvent, _random) is { } cue)
            _play(BattleCues.SoundName(cue));
    }

    public void Dispose()
    {
        _events.Unregister(this);
        foreach ((AnimatedSpriteComponent sprite, EventHandler<AnimationEventAsset> listener) in _fighters)
            sprite.AnimationEventTriggered -= listener;
        _fighters.Clear();
    }

    private void OnAnimationEvent(FighterMeleeStats fighter, string name)
    {
        if (BattleCues.OfAnimationEvent(name) is { } cue)
            _play(BattleCues.SoundName(cue));
        else if (FighterAnimationEvents.VoiceNumber(name) is { } number && fighter.VoiceSoundName(number) is { } voice)
            _play(voice);
    }
}
