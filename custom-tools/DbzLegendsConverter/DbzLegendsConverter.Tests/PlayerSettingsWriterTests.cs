using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.UserSettings;
using DbzLegendsConverter;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class PlayerSettingsWriterTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-player-settings-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public PlayerSettingsWriterTests()
    {
        Directory.CreateDirectory(_output);
        EngineEnvironment.ProjectPath = _output;
        EditorAssetCatalogService.Clear();
    }

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        Directory.Delete(_output, recursive: true);
    }

    private UserSettingsAsset WriteAndLoad()
    {
        PlayerSettingsWriter.Write(BootExeConstants.Read(GameData.File(ConverterInputs.BootExe)));
        var asset = new UserSettingsAsset();
        asset.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, PlayerSettingsWriter.RelativePath))));
        return asset;
    }

    [Fact]
    public void The_engine_loads_the_settings_of_the_options_screen()
    {
        UserSettingsAsset asset = WriteAndLoad();

        Assert.Equal(new[] { "audio.output", "game.difficulty", "input.player1", "input.player2" }, asset.Settings.Select(setting => setting.Name));
        Assert.Equal(new[] { "stereo", "mono" }, asset.Settings[0].Values);
        Assert.Equal(new[] { "normal", "super", "potara" }, asset.Settings[1].Values);
        for (int player = 1; player <= 2; player++)
        {
            Assert.Equal(player, asset.Settings[1 + player].Player);
            Assert.Equal(OptionsScreenSource.ActionNames, asset.Settings[1 + player].Actions);
        }
    }

    // FUN_8002165C @ 0x8002165C: "sh zero,0xF01C(at)" for the difficulty, "sh zero,0xF01E(at)" for the audio output.
    [Theory]
    [InlineData(1, 0x80021704, 0xA420F01C)]
    [InlineData(0, 0x8002170C, 0xA420F01E)]
    public void A_default_is_the_value_the_boot_executable_stores(int setting, uint address, uint storeOfZero)
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.BootExe));
        uint textAddress = BitConverter.ToUInt32(file, 0x18);
        Assert.Equal(storeOfZero, BitConverter.ToUInt32(file, (int)(address - textAddress) + 0x800));

        UserSettingDefinition definition = WriteAndLoad().Settings[setting];
        Assert.Equal(definition.Values[0], definition.Default);
    }

    [Fact]
    public void The_project_names_its_settings()
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!);
        string projectFile = ProjectWriter.Write(_output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            OptionsScreenSource.Read(inputs.UsagiBPath, SelectExeConstants.Read(inputs.SelectExePath)),
            BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath), ModeSelectSourceTests.Read());

        JObject project = JObject.Parse(File.ReadAllText(projectFile));
        Assert.Equal(GameInputWriter.AssetName, (string)project["PlayerInputMapping"]!);
        Assert.Equal(new[] { 1, 2 }, project["UIGamePads"]!.Values<int>());
        Assert.Equal(PlayerSettingsWriter.AssetName, (string)JObject.Parse(File.ReadAllText(projectFile))["UserSettings"]!);
        JToken info = Assert.Single(JObject.Parse(File.ReadAllText(Path.Combine(_output, "AssetInfos.json")))["asset_infos"]!,
            info => (string)info["name"]! == PlayerSettingsWriter.AssetName);
        Assert.Equal(PlayerSettingsWriter.RelativePath, (string)info["file_name"]!);
    }
}
