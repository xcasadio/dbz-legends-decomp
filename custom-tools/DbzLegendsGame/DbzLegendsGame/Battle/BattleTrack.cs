using CasaEngine.Core.Logging;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Streaming;

namespace DbzLegendsGame.Battle;

/// <summary>Plays the music of a battle, at the volume of each phase.</summary>
public sealed class BattleTrack : IDisposable
{
    private readonly BattleMusic _music;
    private readonly MusicPlayer? _player;
    private readonly MusicTrackHandle _track;
    private BattlePhase _phase = BattlePhase.Opening;

    /// <param name="audio">The sounds of the game; null for a game without sound.</param>
    public BattleTrack(BattleMusic music, AudioService? audio, AssetContentManager assets)
    {
        ArgumentNullException.ThrowIfNull(music);
        _music = music;
        if (audio is null)
            return;

        string name = SoundOf(music.Sequence);
        if (AssetCatalog.Get(name) is not { } info)
        {
            Logs.WriteWarning($"The project has no music '{name}': the battle is silent.");
            return;
        }

        _player = audio.Music;
        using AssetHandle<SoundAsset> sound = assets.Acquire<SoundAsset>(info.Id);
        _track = _player.Play(sound.Asset);
        Fade(BattlePhase.Opening);
    }

    /// <summary>The name of the sound of a sequence.</summary>
    public static string SoundOf(int sequence) => $"sequence-{sequence:D2}";

    /// <summary>Goes to the volume of the phase, once.</summary>
    public void Follow(BattlePhase phase)
    {
        if (phase == _phase)
            return;
        _phase = phase;
        Fade(phase);
    }

    public void Dispose() => _player?.Stop(_track);

    private void Fade(BattlePhase phase)
    {
        MusicLevel level = _music.LevelOf(phase);
        _player?.FadeVolume(_track, level.Volume, level.FadeSeconds);
    }
}
