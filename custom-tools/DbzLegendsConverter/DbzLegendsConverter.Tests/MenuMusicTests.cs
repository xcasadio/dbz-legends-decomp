using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Mixing;
using CasaEngine.Framework.Audio.Streaming;
using DbzLegendsConverter;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class MenuMusicTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"dbz-menu-music-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public MenuMusicTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void The_music_is_the_track_of_the_disc_streamed_in_a_loop_on_the_music_bus()
    {
        string track = ConverterInputs.FindMenuMusic(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!);
        EngineEnvironment.ProjectPath = _root;
        EditorAssetCatalogService.Clear();
        MenuMusicWriter.Write(MenuMusicSource.Read(track));

        var sound = new SoundAsset();
        sound.Load(JObject.Parse(File.ReadAllText(Path.Combine(_root, MenuMusicWriter.SoundRelativePath))));
        Assert.True(sound.IsStreaming);
        Assert.True(sound.IsLooped);
        Assert.Equal(0, sound.LoopStartSample);
        Assert.Equal(1f, sound.Volume);
        Assert.Equal(AudioBusNames.Music, sound.BusName);

        string wav = EditorAssetCatalogService.AssetInfos.Single(info => info.Id == sound.AudioFileAssetId).FileName;
        Assert.Equal(File.ReadAllBytes(track), File.ReadAllBytes(Path.Combine(_root, wav)));

        // 67.2 s, the length of track 3 (docs/OPTIONS_AND_SAVE_STUDY.md, 1.6).
        using var reader = new WavStreamReader(File.OpenRead(Path.Combine(_root, wav)));
        Assert.Equal(67.2, reader.Format.SampleFrameCount / 44100.0, 1);
    }

    // VS.EXE plays track 5 without the flag that plays a track again (docs/VS_SELECT_STUDY.md, 7). The cue sheet of the disc
    // gives it 15 s.
    [Fact]
    public void The_result_music_is_track_5_played_once()
    {
        string track = ConverterInputs.FindTrack(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!, ConverterInputs.ResultMusicSuffix);
        EngineEnvironment.ProjectPath = _root;
        EditorAssetCatalogService.Clear();
        MenuMusicWriter.WriteResult(MenuMusicSource.Read(track));

        var sound = new SoundAsset();
        sound.Load(JObject.Parse(File.ReadAllText(Path.Combine(_root, MenuMusicWriter.ResultSoundRelativePath))));
        Assert.True(sound.IsStreaming);
        Assert.False(sound.IsLooped);
        Assert.Equal(AudioBusNames.Music, sound.BusName);

        string wav = EditorAssetCatalogService.AssetInfos.Single(info => info.Id == sound.AudioFileAssetId).FileName;
        Assert.Equal(File.ReadAllBytes(track), File.ReadAllBytes(Path.Combine(_root, wav)));
        using var reader = new WavStreamReader(File.OpenRead(Path.Combine(_root, wav)));
        Assert.Equal(15.0, reader.Format.SampleFrameCount / 44100.0, 1);
    }

    [Theory]
    [InlineData(22, 1)] // One channel.
    [InlineData(34, 8)] // 8 bits a sample.
    [InlineData(0, 0)]  // Not a RIFF file.
    public void Another_format_is_refused_with_the_name_of_the_file(int offset, byte value)
    {
        byte[] wav = File.ReadAllBytes(ConverterInputs.FindMenuMusic(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!))[..4096];
        wav[offset] = value;
        string path = Path.Combine(_root, "track (1).wav");
        File.WriteAllBytes(path, wav);

        Assert.Contains(path, Assert.Throws<InvalidDataException>(() => MenuMusicSource.Read(path)).Message);
    }

    [Theory]
    [InlineData()]
    [InlineData("a (1).wav", "b (1).wav")]
    [InlineData("a (11).wav", "a.wav")]
    public void No_track_or_several_are_refused(params string[] files)
    {
        Directory.CreateDirectory(Path.Combine(_root, ConverterInputs.TracksDirectory));
        foreach (string file in files)
            File.WriteAllBytes(Path.Combine(_root, ConverterInputs.TracksDirectory, file), Array.Empty<byte>());

        Assert.Contains("(1).wav", Assert.Throws<FileNotFoundException>(() => ConverterInputs.FindMenuMusic(_root)).Message);
    }

    [Theory]
    [InlineData()]
    [InlineData("a (1).wav", "a (13).wav")]
    [InlineData("a (3).wav", "b (3).wav")]
    public void No_result_music_or_several_are_refused(params string[] files)
    {
        Directory.CreateDirectory(Path.Combine(_root, ConverterInputs.TracksDirectory));
        foreach (string file in files)
            File.WriteAllBytes(Path.Combine(_root, ConverterInputs.TracksDirectory, file), Array.Empty<byte>());

        Assert.Contains("(3).wav", Assert.Throws<FileNotFoundException>(() => ConverterInputs.FindTrack(_root, ConverterInputs.ResultMusicSuffix)).Message);
    }
}
