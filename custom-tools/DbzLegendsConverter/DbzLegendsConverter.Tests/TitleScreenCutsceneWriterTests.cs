using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Cutscenes.Serialization;
using DbzLegendsConverter;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class TitleScreenCutsceneWriterTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-title-cutscene-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    private static TitleExeConstants Constants() => TitleExeConstants.Read(GameData.File(ConverterInputs.TitleExe));

    private void Convert()
        => ProjectWriter.Write(_output, TitleScreenSource.Read(GameData.File(ConverterInputs.TitleB)), Constants());

    private JObject Document(string name)
        => JObject.Parse(File.ReadAllText(Path.Combine(_output, TitleScreenCutsceneWriter.CutscenesDirectory, name + ".cutscene")));

    private static IEnumerable<JObject> Actions(JToken node)
    {
        if (node is JObject action && action["type"] != null)
            yield return action;

        foreach (JToken child in node.Children())
        {
            foreach (JObject nested in Actions(child))
                yield return nested;
        }
    }

    [Theory]
    [InlineData(TitleScreenCutsceneWriter.EntranceName)]
    [InlineData(TitleScreenCutsceneWriter.ExitName)]
    public void Each_cutscene_loads_back_and_passes_the_engine_validation(string name)
    {
        Convert();
        var loaded = new CutsceneAsset();
        CutsceneAssetJsonSerializer.Load(loaded, Document(name));

        CutsceneValidationResult result = loaded.Validate();
        Assert.True(result.IsValid, string.Join("; ", result.Messages.Select(message => $"{message.Path}: {message.Message}")));
    }

    [Theory]
    [InlineData(TitleScreenCutsceneWriter.EntranceName)]
    [InlineData(TitleScreenCutsceneWriter.ExitName)]
    public void No_cutscene_counts_frames(string name)
    {
        Convert();
        var types = Actions(Document(name)["root_action"]!).Select(action => (string)action["type"]!).ToList();

        Assert.NotEmpty(types);
        Assert.DoesNotContain("WaitFrames", types);
        Assert.DoesNotContain("FadeScreenFrames", types);
    }

    // The slide moves 0xa0 group units per frame, 80 pixels through the 1/2 projection, and the bands 0x50 pixels per frame:
    // both at step x frame rate.
    [Fact]
    public void A_slide_speed_is_the_step_times_the_frame_rate()
    {
        Convert();
        TitleExeConstants constants = Constants();
        var moves = Actions(Document(TitleScreenCutsceneWriter.EntranceName)["root_action"]!)
            .Where(action => (string)action["type"]! == "MoveSprite")
            .ToDictionary(action => (string)action["entity"]!, action => (double)action["speed"]!);

        double expected = 80 * constants.FramesPerSecond;
        Assert.Equal(expected, moves["title-logo-0"], 3);
        Assert.Equal(expected, moves["title-copyright-0"], 3);
        Assert.Equal(expected, moves["title-band-upper"], 3);
        Assert.Equal(expected, moves["title-band-lower"], 3);
        Assert.False(moves.ContainsKey("title-background-left-0"));
        Assert.False(moves.ContainsKey("title-press-start-0"));
    }

    [Fact]
    public void The_timeline_comes_from_the_constants_of_TITLE_EXE()
    {
        TitleScreenTimeline timeline = TitleScreenTimeline.From(Constants());

        Assert.Equal(16, timeline.FadeInFrames);    // 0x80 / 8
        Assert.Equal(4, timeline.SlideFrames);      // 0x280 / 0xa0, and 0x140 / 0x50 for the bands
        Assert.Equal(8, timeline.BlinkPeriodFrames);
        Assert.Equal(25, timeline.BlinkCycles);     // 50 toggles below 0x191 frames
        Assert.Equal(1, timeline.IdleTailFrames);   // 0x191 - 400
        Assert.Equal(16, timeline.FadeOutFrames);   // 0x80 / 8
        Assert.Equal(16 / Constants().FramesPerSecond, timeline.Seconds(16), 5);
    }

    [Fact]
    public void The_world_starts_the_entrance_whose_exit_on_start_names_the_exit_cutscene()
    {
        Convert();
        var catalog = JObject.Parse(File.ReadAllText(Path.Combine(_output, "AssetInfos.json")))["asset_infos"]!
            .ToDictionary(info => (string)info["name"]!, info => info);
        JObject world = JObject.Parse(File.ReadAllText(Path.Combine(_output, TitleScreenWorldWriter.WorldRelativePath)));

        Assert.Equal((string)catalog[TitleScreenCutsceneWriter.EntranceName]["id"]!, (string)world["startup_cutscene_asset_id"]!);

        JObject exitOnInput = Actions(Document(TitleScreenCutsceneWriter.EntranceName)["root_action"]!)
            .Single(action => (string)action["type"]! == "ExitOnInput");
        Assert.Equal(TitleScreenCutsceneWriter.ExitName, (string)exitOnInput["next_cutscene"]!);
        Assert.True(catalog.ContainsKey(TitleScreenCutsceneWriter.ExitName));
        Assert.True(catalog.ContainsKey((string)exitOnInput["mapping"]!));
    }
}
