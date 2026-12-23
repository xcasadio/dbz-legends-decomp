using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Models;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.World;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>What another world needs to show an arena that is already written.</summary>
public sealed record BattleArenaAssets(BattleArenaSource Source, Guid GroundModel, Guid BackdropModel)
{
    /// <summary>The ground and the backdrop.</summary>
    public Entity[] BuildScenery(string worldName) =>
    [
        BattleArenaWorlds.ModelEntity(worldName, "ground", GroundModel),
        BattleArenaWorlds.ModelEntity(worldName, "backdrop", BackdropModel),
    ];
}

/// <summary>
/// Writes the battle arenas under <see cref="EngineEnvironment.ProjectPath"/>, with the engine's own writers. The catalog
/// is not saved here: the project writer saves it once.
/// </summary>
public static class BattleArenaWriter
{
    public const string Directory = "Arenas";

    /// <summary>The cutscene every arena world starts with.</summary>
    public const string OpeningName = "arena-opening-camera";

    public static readonly string OpeningPath = Path.Combine(Directory, OpeningName + ".cutscene");

    public static string GroundName(int arena) => $"arena-{arena}-ground";

    public static string BackdropName(int arena) => $"arena-{arena}-backdrop";

    public static string WorldName(int arena) => $"arena-{arena}";

    public static string WorldPath(string name) => Path.Combine(Directory, name + ".world");

    public static string MaterialPath(string name) => Path.Combine(Directory, name + ".material");

    public static string ModelPath(string name) => Path.Combine(Directory, name + ".staticModel");

    public static IReadOnlyList<BattleArenaAssets> Write(IReadOnlyList<BattleArenaSource> arenas, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(arenas);
        ArgumentNullException.ThrowIfNull(constants);
        if (arenas.Count == 0)
            return [];

        foreach (string directory in new[] { TitleScreenAssetWriter.ImagesDirectory, Directory })
            System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, directory));

        BattleArenaShot shot = BattleArenaCamera.Opening(constants);
        CutsceneAsset opening = BattleArenaCamera.BuildCutscene(OpeningName, constants, shot);
        Save(opening, opening.Id, OpeningName, OpeningPath);

        var written = new List<BattleArenaAssets>();
        foreach (BattleArenaSource arena in arenas)
        {
            string ground = GroundName(arena.Number);
            Guid groundMaterial = WriteMaterial(ground, arena.Ground, disableFog: false);
            Guid groundModel = WriteModel(BattleArenaModels.Ground(constants, arena.Ground.Width, ground, groundMaterial));

            string backdrop = BackdropName(arena.Number);
            Guid backdropMaterial = WriteMaterial(backdrop, BattleArenaImages.Backdrop(arena), disableFog: true);
            Guid backdropModel = WriteModel(BattleArenaModels.Backdrop(constants, backdrop, backdropMaterial));

            var assets = new BattleArenaAssets(arena, groundModel, backdropModel);
            written.Add(assets);

            string name = WorldName(arena.Number);
            World world = BattleArenaWorlds.Build(arena, constants, name, WorldPath(name));
            world.StartupCutsceneAssetId = opening.Id;
            EditorWorldWriter.SaveWorld(world,
                [BattleArenaCamera.BuildEntity(name, constants, shot), .. assets.BuildScenery(name)]);
            EditorAssetCatalogService.Add(world.Id, name, world.FileName);
        }

        return written;
    }

    /// <summary>The picture, its texture and an unlit material that repeats it without smoothing; returns the material id.</summary>
    private static Guid WriteMaterial(string name, PsxImageDecoder.RgbaImage image, bool disableFog)
    {
        var material = new MaterialAsset("unlit-texture") { Name = name, SamplerStateName = "PointWrap" };
        material.SetPropertyValue("base_color_texture", MaterialValue.FromTextureId(TitleScreenAssetWriter.WriteTexture(image, name)));
        if (disableFog)
            material.SetPropertyValue("disable_fog", MaterialValue.FromBoolean(true));
        Save(material, material.Id, name, MaterialPath(name));
        return material.Id;
    }

    private static Guid WriteModel(StaticModel model)
    {
        Save(model, model.Id, model.Name, ModelPath(model.Name));
        return model.Id;
    }

    private static void Save(object asset, Guid id, string name, string relativePath)
    {
        EditorAssetWriterService.SaveAsset(relativePath, asset);
        EditorAssetCatalogService.Add(id, name, relativePath);
    }
}
