using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Models;
using CasaEngine.Framework.Scene.World;
using PsxTools;

namespace DbzLegendsConverter;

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

    public static void Write(IReadOnlyList<BattleArenaSource> arenas, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(arenas);
        ArgumentNullException.ThrowIfNull(constants);
        if (arenas.Count == 0)
            return;

        foreach (string directory in new[] { TitleScreenAssetWriter.ImagesDirectory, Directory })
            System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, directory));

        CutsceneAsset opening = BattleArenaCamera.BuildCutscene(OpeningName, constants);
        Save(opening, opening.Id, OpeningName, OpeningPath);

        foreach (BattleArenaSource arena in arenas)
        {
            string ground = GroundName(arena.Number);
            PsxImageDecoder.RgbaImage shownGround = BattleArenaImages.ShownGround(arena, constants);
            Guid groundMaterial = WriteMaterial(ground, shownGround);
            int cells = arena.Ground.Width / (constants.GroundCellLastTexel + 1);
            Guid groundModel = WriteModel(BattleArenaModels.Ground(constants, cells, ground, groundMaterial));

            string backdrop = BackdropName(arena.Number);
            Guid backdropMaterial = WriteMaterial(backdrop, BattleArenaImages.ShownBackdrop(arena, constants));
            Guid backdropModel = WriteModel(BattleArenaModels.Backdrop(constants, backdrop, backdropMaterial));

            string name = WorldName(arena.Number);
            World world = BattleArenaWorlds.Build(arena, constants, shownGround, name, WorldPath(name));
            world.StartupCutsceneAssetId = opening.Id;
            EditorWorldWriter.SaveWorld(world,
            [
                BattleArenaCamera.BuildEntity(name, constants),
                BattleArenaWorlds.SceneryEntity(name, "ground", groundModel, priority: 0),
                BattleArenaWorlds.SceneryEntity(name, "backdrop", backdropModel, priority: 1),
            ]);
            EditorAssetCatalogService.Add(world.Id, name, world.FileName);
        }
    }

    /// <summary>The picture, its texture and an unlit material that repeats it without smoothing; returns the material id.</summary>
    private static Guid WriteMaterial(string name, PsxImageDecoder.RgbaImage image)
    {
        var material = new MaterialAsset("unlit-texture") { Name = name, SamplerStateName = "PointWrap" };
        material.SetPropertyValue("base_color_texture", MaterialValue.FromTextureId(TitleScreenAssetWriter.WriteTexture(image, name)));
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
