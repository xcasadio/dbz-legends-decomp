using System.Globalization;
using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class SuperSceneConstantsTests
{
    private static readonly SuperSceneConstants Constants = SuperSceneConstants.Read(GameData.File(ConverterInputs.VsExe));
    private static readonly Microsoft.Xna.Framework.BoundingBox Arena = BattleArenaLimits.Places(BattleFlightConstants.Read(GameData.File(ConverterInputs.VsExe)));

    private static SuperSceneTable Written()
    {
        string? previousProjectPath = EngineEnvironment.ProjectPath;
        string output = Path.Combine(Path.GetTempPath(), $"dbz-super-scenes-{Guid.NewGuid():N}");
        EngineEnvironment.ProjectPath = output;
        EditorAssetCatalogService.Clear();
        try
        {
            SuperSceneDataWriter.Write(Constants, Arena);
            EditorAssetCatalogService.Save();
            var content = new AssetContentManager();
            BattleData.Register(content.TypedDataSchemas);
            AssetCatalog.Load(Path.Combine(output, "AssetInfos.json"));
            AssetLoaderRegistry.RegisterLoaders(content);
            AssetInfo asset = Assert.Single(AssetCatalog.AssetInfos);
            Assert.Equal(SuperSceneDataWriter.TablePath, asset.FileName);
            return content.LoadCopy<TypedDataAsset>(asset.Id).ReadData<SuperSceneTable>();
        }
        finally
        {
            EngineEnvironment.ProjectPath = previousProjectPath;
            EditorAssetCatalogService.Clear();
            Directory.Delete(output, recursive: true);
        }
    }

    // The scenarios of the specification, with the damage and the music of each scene.
    [Fact]
    public void The_written_table_gives_the_scenes_of_the_characters()
    {
        SuperSceneTable table = Written();

        Assert.Equal([1, 2], table.CharacterOf(1).Scenes);
        Assert.Equal([49, 1], table.CharacterOf(2).Scenes);
        Assert.Equal([42, 43, 44], table.CharacterOf(26).Scenes);
        Assert.Equal(new SuperScene(1, "CH_01", 500, "sequence-00"), table.SceneOf(1));
        Assert.Equal(new SuperScene(2, "CH_02", 650, "sequence-01"), table.SceneOf(2));
        Assert.Equal([(36, 0, 51), (36, 1, 52), (36, 2, 53)], table.Groups.Select(group => (group.Character, group.Teammates, group.Scene)));
        Assert.Equal(["CH_32_1", "CH_32_2", "CH_32_3"], table.Groups.Select(group => table.SceneOf(group.Scene).Name));
        Assert.Equal(new SuperSceneBonus(1, 2, 5), Assert.Single(table.Bonuses));
        // The game places the second ones at 500, out of its own limits (480).
        Assert.Equal([new SuperScenePlace(400, 0, 0), new SuperScenePlace(480, 0, 400), new SuperScenePlace(400, 0, -400)], table.AttackerPlaces);
        Assert.Equal([new SuperScenePlace(-400, 0, 0), new SuperScenePlace(-480, 0, -400), new SuperScenePlace(-400, 0, 400)], table.TargetPlaces);
    }

    [Fact]
    public void Every_scene_that_is_played_has_its_file_and_takes_health()
    {
        SuperSceneTable table = SuperSceneDataWriter.Table(Constants, Arena);

        Assert.Equal(Enumerable.Range(1, 38), table.Characters.Select(character => character.Number));
        Assert.Equal(50, Constants.Scenes.Where(scene => scene.IsUsed).Select(scene => scene.File).Distinct().Count());
        Assert.All(Constants.Scenes.Where(scene => scene.IsUsed), scene => Assert.True(File.Exists(GameData.File(scene.File))));
        Assert.All(table.Scenes, scene => Assert.InRange(scene.Damage, 300, 700));
        Assert.Equal([8, 40], Constants.Scenes.Where(scene => !scene.IsUsed).Select(scene => scene.Number));
    }

    [Fact]
    public void The_ki_after_a_scene_is_the_maximum()
        => Assert.Equal(BattleFlightConstants.Read(GameData.File(ConverterInputs.VsExe)).KiMaximum, Constants.KiAfterScene);

    [Fact]
    public void Each_disassembly_gives_its_value()
    {
        foreach (ExeConstant constant in SuperSceneConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            Assert.Equal(immediate.StartsWith('-') ? -value : value, Constants.Get(constant.Name));
            Assert.Equal(Constants.Get(constant.Name), typeof(SuperSceneConstants).GetProperty(constant.Name)!.GetValue(Constants));
        }
    }

    // File offsets: 0x800 + address - 0x80020000.
    [Theory]
    // GroupSceneOfThree @ 0x8003541C: ori (0x34) becomes addiu (0x24), same immediate.
    [InlineData(0x15C1F, 0x34, 0x24, "'GroupSceneOfThree' at 0x8003541C")]
    // The scene of a group @ 0x80035414 becomes the empty scene 40.
    [InlineData(0x15C14, 0x34, 0x28, "'GroupSceneOfTwo' is 40")]
    // The instruction that takes the address of the damage table @ 0x80036BA0.
    [InlineData(0x173A0, 0x64, 0x66, "'Damage' at 0x80036BA0")]
    // The first scene of the character 1 @ 0x80082167.
    [InlineData(0x62967, 0x01, 0x00, "'CharacterScenes of 1' is 0")]
    // The file name of the scene 1 @ 0x80081A6B.
    [InlineData(0x6226B, 0x5C, 0x2F, "'SceneFiles' at 0x80081A6B")]
    public void A_different_executable_is_refused(int offset, byte before, byte after, string message)
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.VsExe));
        Assert.Equal(before, file[offset]);
        file[offset] = after;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-super-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => SuperSceneConstants.Read(modified));
            Assert.Contains(message, exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }

    // The scene 31 never ends in the evaluator; its character has another one.
    [Fact]
    public void Every_character_has_a_scene_in_the_project()
    {
        int[] missing = Enumerable.Range(1, SuperSceneConstants.CharacterCount).SelectMany(Constants.ScenesOf).Distinct().Except(SuperSceneSource.Written).ToArray();

        Assert.Equal([31], missing);
        Assert.All(Enumerable.Range(1, SuperSceneConstants.CharacterCount), character => Assert.Contains(Constants.ScenesOf(character), SuperSceneSource.Written.Contains));
        Assert.All(SuperSceneSource.Written, number => Assert.Contains(Enumerable.Range(1, SuperSceneConstants.CharacterCount), character => Constants.ScenesOf(character).Contains(number)));
    }
}
