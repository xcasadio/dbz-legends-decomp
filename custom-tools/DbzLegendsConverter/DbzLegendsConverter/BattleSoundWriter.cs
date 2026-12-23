using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Mixing;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the battle sounds under <see cref="EngineEnvironment.ProjectPath"/> as ordinary <c>.wav</c> files and
/// <c>.sound</c> assets, with the engine's own writers. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class BattleSoundWriter
{
    public static void Write(BattleSoundSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        WriteShortSounds(source.Sounds);
        WriteMusic(source.Music);
    }

    private static void WriteShortSounds(IReadOnlyList<BattleSound> sounds)
    {
        // The audio file of each content already written.
        var written = new Dictionary<string, (Guid AudioFile, int? LoopStart)>();
        foreach (BattleSound sound in sounds)
        {
            if (!written.TryGetValue(sound.ContentKey, out (Guid AudioFile, int? LoopStart) content))
            {
                ShortSound rendered = sound.Render();
                content = (WriteWav(sound.Directory, sound.Name, rendered.Samples, 1, rendered.SampleRate), rendered.LoopStart);
                written.Add(sound.ContentKey, content);
            }

            WriteSound(sound.Directory, new SoundAsset
            {
                Name = sound.Name,
                AudioFileAssetId = content.AudioFile,
                Volume = sound.Volume,
                BusName = sound.BusName,
                IsLooped = content.LoopStart is not null,
                LoopStartSample = content.LoopStart ?? 0,
            });
        }
    }

    private static void WriteMusic(BattleMusicSource music)
    {
        // Each sequence is rendered on its own; they are written in order, so that the catalog stays the same.
        IEnumerable<RenderedMusic> rendered = Enumerable.Range(0, music.Sequences.Count)
            .AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Min(4, Environment.ProcessorCount))
            .WithMergeOptions(ParallelMergeOptions.NotBuffered)
            .Select(music.Render);
        int number = 0;
        foreach (RenderedMusic sound in rendered)
        {
            string name = BattleMusicSource.Name(number++);
            WriteSound(BattleSoundSource.MusicDirectory, new SoundAsset
            {
                Name = name,
                AudioFileAssetId = WriteWav(BattleSoundSource.MusicDirectory, name, sound.Samples, RenderedMusic.ChannelCount, RenderedMusic.SampleRate),
                // The volume of the battle music is in the file.
                Volume = 1f,
                BusName = AudioBusNames.Music,
                IsStreaming = true,
                IsLooped = sound.LoopStart is not null,
                LoopStartSample = sound.LoopStart ?? 0,
            });
        }
    }

    /// <summary>Writes the audio file and its catalog entry; returns its id.</summary>
    private static Guid WriteWav(string directory, string name, ReadOnlySpan<short> samples, int channelCount, int sampleRate)
    {
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, directory));
        string relativePath = Path.Combine(directory, name + ".wav");
        WavFile.Write(Path.Combine(EngineEnvironment.ProjectPath, relativePath), samples, channelCount, sampleRate);
        Guid id = Ids.For("wav:" + relativePath);
        EditorAssetCatalogService.Add(id, name + "-audio", relativePath);
        return id;
    }

    private static void WriteSound(string directory, SoundAsset asset)
    {
        string relativePath = Path.Combine(directory, asset.Name + ".sound");
        if (!EditorAssetWriterService.TrySerializeAsset(asset, out JObject document))
            throw new InvalidOperationException("The engine does not write sound assets.");

        // A SoundAsset cannot be built with a given id: the document takes the one that stays from run to run.
        Guid id = Ids.For("sound:" + relativePath);
        document["id"] = id.ToString();
        EditorAssetWriterService.SaveDocument(relativePath, document);
        EditorAssetCatalogService.Add(id, asset.Name, relativePath);
    }
}
