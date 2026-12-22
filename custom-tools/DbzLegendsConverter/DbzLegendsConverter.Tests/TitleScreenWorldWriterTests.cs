using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsConverter;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class TitleScreenWorldWriterTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-title-world-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(_output))
            Directory.Delete(_output, recursive: true);
    }

    private static TitleExeConstants Constants() => TitleExeConstants.Read(GameData.File(ConverterInputs.TitleExe));

    private string Convert()
    {
        TitleScreenSource source = TitleScreenSource.Read(GameData.File(ConverterInputs.TitleB));
        return ProjectWriter.Write(_output, source, Constants());
    }

    private JObject WorldDocument() => JObject.Parse(File.ReadAllText(Path.Combine(_output, TitleScreenWorldWriter.WorldRelativePath)));

    private static IEnumerable<JObject> Entities(JObject world)
        => world["entity_references"]!.Select(reference => (JObject)reference["entity"]!);

    [Fact]
    public void The_world_loads_with_the_engine_and_holds_a_camera_the_sprites_and_the_bands()
    {
        Convert();
        JObject document = WorldDocument();

        var loaded = new World();
        loaded.Load(document);
        Assert.Equal(TitleScreenWorldWriter.WorldName, loaded.Name);
        Assert.Equal(Color.Black, loaded.EnvironmentSettings.BackgroundColor);

        var names = Entities(document).Select(entity => (string)entity["name"]!).ToList();
        Assert.Equal("camera", names[0]);
        Assert.Equal(1 + 11 + 2, names.Count);
        Assert.Contains("title-band-upper", names);
        Assert.Contains("title-band-lower", names);
        Assert.Equal(nameof(Camera2dComponent), (string)Entities(document).First()["root_component"]!["type"]!);
    }

    [Fact]
    public void Every_sprite_entity_names_a_catalogued_sprite_file()
    {
        Convert();
        var catalog = JObject.Parse(File.ReadAllText(Path.Combine(_output, "AssetInfos.json")))["asset_infos"]!
            .ToDictionary(info => (string)info["name"]!, info => (string)info["file_name"]!);

        foreach (JObject entity in Entities(WorldDocument()).Skip(1))
        {
            JObject root = (JObject)entity["root_component"]!;
            Assert.Equal(nameof(StaticSpriteComponent), (string)root["type"]!);
            string sprite = (string)root["spriteDataName"]!;
            Assert.True(catalog.ContainsKey(sprite), $"{entity["name"]} names '{sprite}', which is not in the catalog.");
            Assert.True(File.Exists(Path.Combine(_output, catalog[sprite])));
        }

        Assert.Equal(TitleScreenWorldWriter.WorldRelativePath, catalog[TitleScreenWorldWriter.WorldName]);
    }

    // The bands darken by 0x60 / 0x80 of white, drawn over the background and under the text (ADR-0131 draw order).
    [Fact]
    public void The_bands_are_subtractive_at_75_percent_between_the_background_and_the_text()
    {
        Convert();
        var roots = Entities(WorldDocument()).Skip(1)
            .ToDictionary(entity => (string)entity["name"]!, entity => (JObject)entity["root_component"]!);

        foreach (string band in new[] { "title-band-upper", "title-band-lower" })
        {
            Assert.Equal(nameof(SpriteBlendMode.Subtractive), (string)roots[band]["blend_mode"]!);
            Assert.Equal(191, (int)roots[band]["color"]!["r"]!);
            Assert.Equal(1, (int)roots[band]["draw_order"]!);
        }

        Assert.Null(roots["title-background-left-0"]["draw_order"]);
        Assert.Equal(2, (int)roots["title-logo-0"]["draw_order"]!);
        Assert.Equal(new Color(191, 191, 191, 255), TitleScreenWorldWriter.BandColor(Constants()));
    }

    // Group origin on screen = (0xa8 + x / 2, 0x80), then world = (screen x - 160, 120 - screen y).
    [Fact]
    public void The_entities_start_where_the_entrance_starts_and_end_where_the_game_shows_them()
    {
        Convert();
        TitleExeConstants constants = Constants();
        var positions = Entities(WorldDocument()).Skip(1).ToDictionary(
            entity => (string)entity["name"]!,
            entity => entity["root_component"]!["local_transform"]!["position"]!);

        // The logo starts 640 group units (320 pixels) to the left and ends with its origin at screen (128, 128).
        Assert.Equal(-32 - 320, (float)positions["title-logo-0"]["x"]!);
        Assert.Equal(-8, (float)positions["title-logo-0"]["y"]!);
        Assert.Equal(-32 + 320, (float)positions["title-copyright-0"]["x"]!);
        Assert.Equal(-32, (float)positions["title-background-left-0"]["x"]!);
        Assert.Equal(224, (float)positions["title-background-right-0"]["x"]!);
        // The upper band starts one screen to the left; the lower one starts one screen to the right, at y 0xbc.
        Assert.Equal(-480, (float)positions["title-band-upper"]["x"]!);
        Assert.Equal(160, (float)positions["title-band-lower"]["x"]!);
        Assert.Equal(120 - 0xbc, (float)positions["title-band-lower"]["y"]!);

        Assert.Equal(new Vector2(128, 128), TitleScreenWorldWriter.GroupOriginOnScreen(constants.LogoXBias, constants));
        Assert.Equal(new Vector2(384, 128), TitleScreenWorldWriter.GroupOriginOnScreen(constants.BackgroundRightX, constants));
    }

    [Fact]
    public void Press_start_starts_hidden()
    {
        Convert();
        var visibility = Entities(WorldDocument()).Skip(1)
            .ToDictionary(entity => (string)entity["name"]!, entity => entity["is_visible"]?.Value<bool>() ?? true);

        Assert.False(visibility["title-press-start-0"]);
        Assert.All(visibility.Where(pair => pair.Key != "title-press-start-0"), pair => Assert.True(pair.Value, pair.Key));
    }

    [Fact]
    public void The_project_file_opens_the_title_world_at_320_by_240()
    {
        string projectFile = Convert();
        JObject project = JObject.Parse(File.ReadAllText(projectFile));

        Assert.Equal(TitleScreenWorldWriter.WorldRelativePath, (string)project["FirstWorldLoaded"]!);
        Assert.Equal(320, (int)project["VirtualResolution"]!["Width"]!);
        Assert.Equal(240, (int)project["VirtualResolution"]!["Height"]!);
        Assert.Equal("IntegerFit", (string)project["VirtualResolution"]!["Mode"]!);
    }
}
