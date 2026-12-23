using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Mixing;

namespace DbzLegendsConverter;

/// <summary>Writes the tracks of the disc: a copy of the wav, and the <c>.sound</c> that streams it on the music bus.</summary>
public static class MenuMusicWriter
{
    public const string AudioDirectory = "Audio";
    public const string SoundName = "menu-music";
    public static readonly string SoundRelativePath = Path.Combine(AudioDirectory, SoundName + ".sound");

    public const string ResultSoundName = "result-music";
    public static readonly string ResultSoundRelativePath = Path.Combine(AudioDirectory, ResultSoundName + ".sound");

    /// <summary>The music of the menus, in a loop.</summary>
    /// <returns>The id of the sound asset.</returns>
    public static Guid Write(MenuMusicSource source) => WriteTrack(source, SoundName, isLooped: true);

    /// <summary>The music of the result screen, played once.</summary>
    /// <returns>The id of the sound asset.</returns>
    public static Guid WriteResult(MenuMusicSource source) => WriteTrack(source, ResultSoundName, isLooped: false);

    private static Guid WriteTrack(MenuMusicSource source, string name, bool isLooped)
    {
        ArgumentNullException.ThrowIfNull(source);

        string wavRelativePath = Path.Combine(AudioDirectory, name + ".wav");
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, AudioDirectory));
        File.Copy(source.Path, Path.Combine(EngineEnvironment.ProjectPath, wavRelativePath), overwrite: true);
        Guid wavId = Ids.For("wav:" + wavRelativePath);
        EditorAssetCatalogService.Add(wavId, name + "-audio", wavRelativePath);

        return SoundAssetWriter.Write(AudioDirectory, new SoundAsset
        {
            Name = name,
            AudioFileAssetId = wavId,
            BusName = AudioBusNames.Music,
            IsStreaming = true,
            IsLooped = isLooped,
        });
    }
}
