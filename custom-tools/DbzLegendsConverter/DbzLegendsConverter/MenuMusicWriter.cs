using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Mixing;

namespace DbzLegendsConverter;

/// <summary>Writes the menu music: a copy of the wav, and the <c>.sound</c> that streams it in a loop on the music bus.</summary>
public static class MenuMusicWriter
{
    public const string AudioDirectory = "Audio";
    public const string SoundName = "menu-music";
    public static readonly string WavRelativePath = Path.Combine(AudioDirectory, SoundName + ".wav");
    public static readonly string SoundRelativePath = Path.Combine(AudioDirectory, SoundName + ".sound");

    /// <returns>The id of the sound asset.</returns>
    public static Guid Write(MenuMusicSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, AudioDirectory));
        File.Copy(source.Path, Path.Combine(EngineEnvironment.ProjectPath, WavRelativePath), overwrite: true);
        Guid wavId = Ids.For("wav:" + WavRelativePath);
        EditorAssetCatalogService.Add(wavId, SoundName + "-audio", WavRelativePath);

        // SoundAsset has no constructor taking its own id, so this id is a new Guid per run, like a texture's.
        var sound = new SoundAsset
        {
            Name = SoundName,
            AudioFileAssetId = wavId,
            BusName = AudioBusNames.Music,
            IsStreaming = true,
            IsLooped = true,
        };
        EditorAssetWriterService.SaveAsset(SoundRelativePath, sound);
        EditorAssetCatalogService.Add(sound.Id, SoundName, SoundRelativePath);
        return sound.Id;
    }
}
