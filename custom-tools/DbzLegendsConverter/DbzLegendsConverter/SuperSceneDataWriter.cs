using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes who plays which super attack scene and what it does to the battle, as a typed data document. The catalog is not
/// saved here: the project writer saves it once.
/// </summary>
public static class SuperSceneDataWriter
{
    public static readonly string TablePath = Path.Combine(BattleFlightDataWriter.Directory, "super-scenes.typeddata");

    public static SuperSceneTable Table(SuperSceneConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);
        // Its own list has one scene, that the group rule always replaces.
        SuperSceneGroup[] groups =
        [
            new(constants.GroupCharacter, 0, constants.GroupSceneAlone),
            new(constants.GroupCharacter, 1, constants.GroupSceneOfTwo),
            new(constants.GroupCharacter, 2, constants.GroupSceneOfThree),
        ];
        HashSet<int> played = [.. constants.CharacterScenes.SelectMany(scenes => scenes), .. groups.Select(group => group.Scene)];
        // The game's y axis is down and its z axis goes away from the viewer (ADR-0004).
        SuperScenePlace[] places = constants.Places.Select(place => new SuperScenePlace(place.X, -place.Y, -place.Z)).ToArray();
        return new SuperSceneTable
        {
            Scenes = constants.Scenes.Where(scene => played.Contains(scene.Number))
                .Select(scene => new SuperScene(scene.Number, scene.Name, scene.Damage, BattleSoundSource.MusicName(scene.Music))).ToArray(),
            Characters = constants.CharacterScenes.Select((scenes, index) => new SuperSceneCharacter(index + 1, scenes)).ToArray(),
            Groups = groups,
            Bonuses = [new(SuperSceneConstants.BonusScene, constants.BonusCharacter, -constants.BonusHealth)],
            AttackerPlaces = places[..(SuperSceneConstants.RoleCount / 2)],
            TargetPlaces = places[(SuperSceneConstants.RoleCount / 2)..],
        };
    }

    public static void Write(SuperSceneConstants constants)
    {
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, BattleFlightDataWriter.Directory));
        var schemas = new TypedDataSchemaRegistry();
        BattleData.Register(schemas);
        TypedDataAsset asset = TypedDataAssetSerializer.Create(schemas, Ids.For("data:" + TablePath), BattleData.SuperScenesSchema,
            BattleData.Version, Table(constants), new JObject { ["source"] = ConverterInputs.VsExe });
        EditorAssetWriterService.SaveAsset(TablePath, asset);
        EditorAssetCatalogService.Add(asset.Id, Path.GetFileNameWithoutExtension(TablePath), TablePath);
    }
}
