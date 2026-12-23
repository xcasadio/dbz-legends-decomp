namespace DbzLegendsGame.Battle;

/// <summary>Which music a battle plays, and how loud. It plays nothing itself.</summary>
public sealed class BattleMusic
{
    private readonly BattleMusicSettings _settings;

    /// <param name="random">Draws the music; a fixed one always gives the same.</param>
    public BattleMusic(BattleMusicSettings settings, Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        _settings = settings;
        Sequence = settings.FirstSequence + random.Next(settings.SequenceCount);
    }

    /// <summary>The number of the sequence.</summary>
    public int Sequence { get; }

    /// <summary>The volume of a phase, and the time to reach it from the one before.</summary>
    public MusicLevel LevelOf(BattlePhase phase) => phase switch
    {
        BattlePhase.Opening => new MusicLevel(_settings.OpeningVolume, 0),
        BattlePhase.SuperAttack => new MusicLevel(0, _settings.SuperAttackFadeSeconds),
        BattlePhase.Finished => new MusicLevel(0, _settings.RampSeconds),
        _ => new MusicLevel(1, _settings.RampSeconds),
    };
}

/// <summary>A volume, where 1 is the one of the fight, and the time to reach it.</summary>
public readonly record struct MusicLevel(float Volume, float FadeSeconds);
