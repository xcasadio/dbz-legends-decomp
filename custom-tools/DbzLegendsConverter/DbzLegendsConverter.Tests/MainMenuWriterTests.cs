using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsConverter;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class MainMenuWriterTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-main-menu-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly string _projectFile;

    public MainMenuWriterTests()
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!);
        ModeSelectSource source = ModeSelectSourceTests.Read();
        _projectFile = ProjectWriter.Write(_output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            source.Options, BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath), source);
    }

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    private JObject Json(string relativePath) => JObject.Parse(File.ReadAllText(Path.Combine(_output, relativePath)));

    private Dictionary<Guid, string> Files() => Json("AssetInfos.json")["asset_infos"]!
        .ToDictionary(info => Guid.Parse((string)info["id"]!), info => (string)info["file_name"]!);

    [Fact]
    public void The_world_of_the_menus_opens_the_mode_menu_and_plays_the_music()
    {
        JObject document = Json(MainMenuWriter.WorldRelativePath);
        var world = new World();
        world.Load(document);
        Dictionary<Guid, string> files = Files();
        Assert.Contains(MainMenuWriter.WorldRelativePath, files.Values);
        Assert.Equal(Color.Black, world.EnvironmentSettings.BackgroundColor);

        string cutsceneFile = files[world.StartupCutsceneAssetId];
        Assert.Equal(MainMenuWriter.CutsceneRelativePath, cutsceneFile);
        var cutscene = new CutsceneAsset();
        cutscene.Load(Json(cutsceneFile));
        Assert.Empty(cutscene.Validate().Messages);
        Assert.Equal(ModeSelectUiWriter.ScreenName, Assert.IsType<OpenScreenCutsceneActionData>(cutscene.RootAction).Target);

        JToken[] components = document["entity_references"]!.Select(reference => reference["entity"]!["root_component"]!).ToArray();
        Assert.Equal(new[] { nameof(Camera2dComponent), nameof(SoundEmitterComponent) }, components.Select(component => (string)component["type"]!));
        var emitter = new SoundEmitterComponent();
        emitter.Load((JObject)components[1]);
        Assert.True(emitter.PlayOnStart);
        Assert.Null(emitter.IsLoopedOverride);

        string soundFile = files[emitter.SoundAssetId];
        Assert.Equal(MenuMusicWriter.SoundRelativePath, soundFile);
        var sound = new SoundAsset();
        sound.Load(Json(soundFile));
        Assert.True(sound.IsLooped && sound.IsStreaming);
    }

    // Two screens open in the world of the menus, so the music goes on from one to the other; the title has its own world.
    [Fact]
    public void The_project_starts_on_the_title_whose_world_has_no_music()
    {
        JObject project = JObject.Parse(File.ReadAllText(_projectFile));

        Assert.Equal(ProjectWriter.WorldRelativePath, (string)project["FirstWorldLoaded"]!);
        Assert.Equal(TitleScreenUiWriter.ScreenName, (string)project["FirstScreenName"]!);
        Assert.DoesNotContain(nameof(SoundEmitterComponent), File.ReadAllText(Path.Combine(_output, ProjectWriter.WorldRelativePath)));

        string screens = Path.Combine(_output, TitleScreenUiWriter.ScreensDirectory);
        string title = File.ReadAllText(Path.Combine(_output, TitleScreenUiWriter.ScreenRelativePath));
        Assert.DoesNotContain(OptionsScreenUiWriter.ScreenName, title);
        Assert.All(Directory.GetFiles(screens, "*.uiscreen").Where(file => Path.GetFileName(file) != "title.uiscreen"),
            file => Assert.DoesNotContain("change_world", File.ReadAllText(file)));
    }

    [Fact]
    public void The_title_starts_again_alone_when_nobody_plays()
    {
        using var host = new ScreenHost(_output, Path.Combine(_output, "player"));
        host.Open(TitleScreenUiWriter.ScreenName);
        while (host.Calls.Count < 4 && host.Time.TotalSeconds < 120)
            host.Step(0.05);

        Assert.Equal(new[] { "open:Title", "close", "open:Title", "close" }, host.Calls);
        Assert.Equal(TitleScreenUiWriter.ScreenName, host.TopName);
        Assert.Single(host.Desktop.Windows);
        Assert.True(host.Time.TotalSeconds > 40, $"{host.Time}");
    }
}
