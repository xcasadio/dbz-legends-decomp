using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Decoding;
using DbzLegendsConverter;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>The sounds of the disc, written once; the tests then read them back.</summary>
public sealed class ConvertedSounds : IDisposable
{
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public ConvertedSounds()
    {
        Source = BattleSoundSource.Read(ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!));
        Directory.CreateDirectory(Output);
        EngineEnvironment.ProjectPath = Output;
        EditorAssetCatalogService.Clear();
        BattleSoundWriter.Write(Source);
        Files = EditorAssetCatalogService.AssetInfos.ToDictionary(info => info.Id, info => info.FileName);
    }

    public string Output { get; } = Path.Combine(Path.GetTempPath(), $"dbz-sounds-{Guid.NewGuid():N}");
    public BattleSoundSource Source { get; }

    /// <summary>The catalog: file by asset id.</summary>
    public IReadOnlyDictionary<Guid, string> Files { get; }

    public SoundAsset Sound(string directory, string name)
    {
        var asset = new SoundAsset();
        asset.Load(JObject.Parse(File.ReadAllText(Path.Combine(Output, directory, name + ".sound"))));
        return asset;
    }

    /// <summary>The audio file of an asset, read by the engine.</summary>
    public DecodedPcm Audio(SoundAsset asset)
    {
        string file = Files[asset.AudioFileAssetId];
        return WavDecoder.Decode(File.ReadAllBytes(Path.Combine(Output, file)), file);
    }

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(Output))
            Directory.Delete(Output, recursive: true);
    }
}

public sealed class BattleSoundProjectTests(ConvertedSounds project) : IClassFixture<ConvertedSounds>
{
    private int CountFiles(string directory, string extension)
        => Directory.GetFiles(Path.Combine(project.Output, directory), "*" + extension).Length;

    [Fact]
    public void Each_sound_has_its_asset_and_equal_sounds_share_their_file()
    {
        Assert.Equal((22, 22), (CountFiles(BattleSoundSource.CueDirectory, ".sound"), CountFiles(BattleSoundSource.CueDirectory, ".wav")));
        Assert.Equal((203, 203), (CountFiles(BattleSoundSource.FighterVoiceDirectory, ".sound"), CountFiles(BattleSoundSource.FighterVoiceDirectory, ".wav")));
        Assert.Equal((281, 126), (CountFiles(BattleSoundSource.SuperAttackDirectory, ".sound"), CountFiles(BattleSoundSource.SuperAttackDirectory, ".wav")));
        Assert.Equal((1643, 1643), (CountFiles(BattleSoundSource.VoiceClipDirectory, ".sound"), CountFiles(BattleSoundSource.VoiceClipDirectory, ".wav")));
        Assert.Equal((19, 19), (CountFiles(BattleSoundSource.MusicDirectory, ".sound"), CountFiles(BattleSoundSource.MusicDirectory, ".wav")));
        Assert.Equal(Directory.GetFiles(project.Output, "*", SearchOption.AllDirectories).Length, project.Files.Count);
    }

    [Fact]
    public void Each_asset_plays_a_file_the_engine_reads()
    {
        foreach (BattleSound sound in project.Source.Sounds)
        {
            SoundAsset asset = project.Sound(sound.Directory, sound.Name);
            DecodedPcm audio = project.Audio(asset);

            Assert.Equal((sound.Name, 0f, false), (asset.Name, asset.Pitch, asset.IsStreaming));
            Assert.Equal(Path.Combine(sound.Directory, sound.Name + ".sound"), project.Files[asset.Id]);
            Assert.Equal(1, audio.ChannelCount);
            Assert.InRange(audio.SampleRate, 8000, 48000);
            Assert.InRange(asset.LoopStartSample, 0, asset.IsLooped ? audio.Samples.Length - 28 : 0);
            Assert.Contains(audio.Samples, sample => Math.Abs((int)sample) > 1000);
        }
    }

    [Theory]
    [InlineData("Cues", "battle-cue-01", 0.504, "Sfx")]
    [InlineData("FighterVoices", "fighter-bank-01-tone-1", 0.441, "Voice")]
    [InlineData("FighterVoices", "fighter-bank-29-tone-7", 0.441, "Voice")]
    [InlineData("SuperAttacks", "scene-01-tone-1", 1, "Sfx")]
    [InlineData("VoiceClips", "voice-clip-0000", 1, "Voice")]
    public void The_volume_and_the_bus_are_those_of_the_group(string directory, string name, double volume, string busName)
    {
        SoundAsset asset = project.Sound(Path.Combine(BattleSoundSource.RootDirectory, directory), name);

        Assert.Equal(volume, asset.Volume, 0.001);
        Assert.Equal(busName, asset.BusName);
    }

    [Fact]
    public void The_looped_sounds_repeat_after_their_rise()
    {
        SoundAsset[] looped = project.Source.Sounds.Select(sound => project.Sound(sound.Directory, sound.Name)).Where(asset => asset.IsLooped).ToArray();

        // 5 common sounds loop, one of which dies; 87 super attack sounds loop.
        Assert.Equal((4, 87), (looped.Count(asset => asset.Name.StartsWith("battle-cue")), looped.Count(asset => asset.Name.StartsWith("scene"))));
        // The latest loop start of the study.
        Assert.InRange(looped.Max(asset => (double)asset.LoopStartSample / project.Audio(asset).SampleRate), 5.7, 9);
        // Where the file ends, the sound goes on at the loop start: no step larger than those of the sound itself.
        foreach (SoundAsset asset in looped)
        {
            short[] samples = project.Audio(asset).Samples;
            int largest = Enumerable.Range((int)asset.LoopStartSample + 1, samples.Length - (int)asset.LoopStartSample - 1).Max(i => Math.Abs(samples[i] - samples[i - 1]));
            Assert.InRange(Math.Abs(samples[asset.LoopStartSample] - samples[^1]), 0, largest);
        }
    }

    // The starts, in slots of 34 sectors, are those of the game's formula (docs/BATTLE_SOUND_STUDY.md, section 2). Clips
    // 1161 and 1279 stop at their end block, before their announced size; the others only have one unused block after it.
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(278, 279, false)]
    [InlineData(1161, 1164, true)]
    [InlineData(1279, 1287, true)]
    [InlineData(1642, 1653, false)]
    public void A_spoken_line_is_its_whole_sample_at_11025_Hz(int number, int slot, bool endsEarly)
    {
        const int SlotSize = 34 * 2048;
        byte[] file = File.ReadAllBytes(GameData.File(BattleSoundSource.VoiceClipFile));
        ReadOnlyMemory<byte> sample = VabLoader.Read(file, slot * SlotSize, slot * SlotSize + 2 * 2048, "clip").Samples[0];

        DecodedPcm audio = project.Audio(project.Sound(BattleSoundSource.VoiceClipDirectory, $"voice-clip-{number:D4}"));

        Assert.Equal(11025, audio.SampleRate);
        Assert.Equal(AdpcmDecoder.Decode(sample.Span).Samples, audio.Samples);
        Assert.Equal(endsEarly, audio.Samples.Length < (sample.Length / 16 - 1) * 28);
    }

    // Seconds of one turn of the loop, or of the events without loop: worked out from the ticks and the tempo of the study.
    [Theory]
    [InlineData(0, true, 12.47)]
    [InlineData(1, true, 12.88)]
    [InlineData(2, true, 11.03)]
    [InlineData(3, true, 14.81)]
    [InlineData(4, true, 12.97)]
    [InlineData(5, true, 16.00)]
    [InlineData(6, true, 13.33)]
    [InlineData(7, true, 13.60)]
    [InlineData(8, true, 56.10)]
    [InlineData(9, true, 55.38)]
    [InlineData(10, true, 61.54)]
    // From its second turn on, sequence 11 starts with the tempo it ends with.
    [InlineData(11, true, 51.69)]
    [InlineData(12, true, 73.33)]
    [InlineData(13, true, 45.91)]
    [InlineData(14, true, 41.63)]
    [InlineData(15, true, 45.33)]
    [InlineData(16, false, 2.27)]
    [InlineData(17, false, 2.17)]
    [InlineData(18, false, 3.49)]
    public void A_sequence_is_a_streamed_music_of_the_duration_of_the_study(int number, bool isLooped, double seconds)
    {
        SoundAsset asset = project.Sound(BattleSoundSource.MusicDirectory, $"sequence-{number:D2}");
        DecodedPcm audio = project.Audio(asset);
        int frames = audio.Samples.Length / 2;

        Assert.Equal((2, 44100), (audio.ChannelCount, audio.SampleRate));
        Assert.Equal((true, isLooped, 1f, "Music"), (asset.IsStreaming, asset.IsLooped, asset.Volume, asset.BusName));
        if (isLooped)
            Assert.InRange((frames - asset.LoopStartSample) / 44100.0, seconds * 0.99, seconds * 1.01);
        else
        {
            // The last sound dies on its own: the file neither cuts it nor adds seconds of silence.
            Assert.InRange(frames / 44100.0, seconds, seconds + 2);
            Assert.InRange(audio.Samples.TakeLast(2 * 441).Max(sample => Math.Abs((int)sample)), 1, 100);
        }
    }

    [Fact]
    public void Each_looped_music_goes_on_at_its_loop_start_without_a_step()
    {
        for (int number = 0; number < 16; number++)
        {
            SoundAsset asset = project.Sound(BattleSoundSource.MusicDirectory, BattleSoundSource.MusicName(number));
            short[] samples = project.Audio(asset).Samples;
            int start = (int)asset.LoopStartSample * 2;
            for (int side = 0; side < 2; side++)
            {
                // The step from the last frame to the loop start, against those of the 50 ms around.
                int step = Math.Abs(samples[start + side] - samples[^(2 - side)]);
                int largest = Enumerable.Range(1, 2205).Max(i => Math.Abs(samples[start + side + i * 2] - samples[start + side + i * 2 - 2]));
                Assert.True(step <= largest, $"sequence {number}, side {side}: a step of {step} at the loop, {largest} around.");
            }
        }
    }

    // The notes the game plays, not the lowest ones of the tones, which differ from the fourth tone on.
    [Theory]
    [InlineData("fighter-bank-01-tone-1", 11025)]
    [InlineData("fighter-bank-01-tone-4", 11671)]
    public void A_fighter_voice_is_written_at_the_rate_of_the_game(string name, int rate)
        => Assert.Equal(rate, project.Audio(project.Sound(BattleSoundSource.FighterVoiceDirectory, name)).SampleRate);

    [Theory]
    [InlineData(2)]
    [InlineData(17)]
    public void A_sequence_rendered_alone_is_the_one_of_its_number(int number)
    {
        ReadOnlyMemory<byte> file = File.ReadAllBytes(GameData.File(BattleSoundSource.MusicFile));
        BattleSoundConstants constants = BattleSoundConstants.Read(GameData.File(ConverterInputs.VsExe));
        VabBank bank = VabLoader.Read(file, 0xA0 * 2048, 0, "BGM.B");
        int start = constants.Sequences[number].Offset + (number < 8 ? 0xA6 * 2048 : 0);

        RenderedMusic alone = SequenceRenderer.Render(SeqLoader.Read(file[start..], "alone"), bank, constants, "alone");

        Assert.Equal(alone.Samples, project.Audio(project.Sound(BattleSoundSource.MusicDirectory, $"sequence-{number:D2}")).Samples);
    }

    [Fact]
    public void Common_sound_11_dies_and_is_played_once()
    {
        SoundAsset asset = project.Sound(BattleSoundSource.CueDirectory, "battle-cue-11");

        Assert.False(asset.IsLooped);
        Assert.Equal(0, project.Audio(asset).Samples[^1]);
    }

    [Fact]
    public void A_very_low_sound_keeps_its_duration()
    {
        BattleSound low = project.Source.Sounds.MinBy(sound => sound.Rate)!;
        Assert.InRange(low.Rate, 3897, 3899);

        ShortSound sound = low.Render();

        Assert.InRange(sound.SampleRate, 8000, 16000);
        Assert.Equal(0, sound.Samples.Length % (28 * 4));
        Assert.Equal(sound.Samples.Length / 4 / low.Rate, sound.Seconds, 0.001);
    }

    [Fact]
    public void Two_conversions_give_the_same_files()
    {
        string second = Path.Combine(project.Output, "second");
        EngineEnvironment.ProjectPath = second;
        try
        {
            EditorAssetCatalogService.Clear();
            BattleSoundWriter.Write(new BattleSoundSource(project.Source.Sounds.Take(40).ToArray(), project.Source.Music.Take(1).ToArray()));
            string[] files = Directory.GetFiles(second, "*", SearchOption.AllDirectories);
            Assert.Equal(82, files.Length);
            Assert.All(files, file => Assert.Equal(File.ReadAllBytes(file), File.ReadAllBytes(Path.Combine(project.Output, Path.GetRelativePath(second, file)))));
        }
        finally
        {
            EngineEnvironment.ProjectPath = project.Output;
            Directory.Delete(second, recursive: true);
        }
    }
}
