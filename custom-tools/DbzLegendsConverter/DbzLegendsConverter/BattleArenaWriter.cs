using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Models;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Battle.Hud;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>What another world needs to show an arena that is already written.</summary>
/// <param name="Opening">The cutscene of the opening shot.</param>
public sealed record BattleArenaAssets(BattleArenaSource Source, Guid GroundModel, Guid BackdropModel, float BackdropDistance, Guid Opening)
{
    /// <summary>
    /// The ground, then the backdrop over it, both behind everything else. The backdrop starts straight ahead of the opening
    /// shot; the script of the arena moves both with the camera.
    /// </summary>
    public Entity[] BuildScenery(string worldName)
    {
        Entity backdrop = BattleArenaWorlds.ModelEntity(
            worldName, ArenaScript.BackdropName, BackdropModel, 1, new Vector3(0, 0, -BackdropDistance));
        Entity ground = BattleArenaWorlds.ModelEntity(worldName, ArenaScript.GroundName, GroundModel, 0, Vector3.Zero);
        // A model is static by default: the engine would go on looking for it at its first place, and stop drawing it.
        backdrop.ApplyExplicitPolicies(EntityPolicySet.DynamicDefault);
        ground.ApplyExplicitPolicies(EntityPolicySet.DynamicDefault);
        return [ground, backdrop];
    }
}

/// <summary>
/// Writes the battle arenas under <see cref="EngineEnvironment.ProjectPath"/>, with the engine's own writers. The catalog
/// is not saved here: the project writer saves it once.
/// </summary>
public static class BattleArenaWriter
{
    public const string Directory = BattleArenas.Directory;

    /// <summary>The opening shot of an arena.</summary>
    public const string OpeningName = "arena-opening-camera";

    public static readonly string OpeningPath = Path.Combine(Directory, OpeningName + ".cutscene");

    /// <summary>The cutscene a battle starts with: its display, then the opening shot.</summary>
    public const string BattleStartName = "arena-battle-start";

    public static readonly string BattleStartPath = Path.Combine(Directory, BattleStartName + ".cutscene");

    public static string GroundName(int arena) => $"arena-{arena}-ground";

    public static string BackdropName(int arena) => $"arena-{arena}-backdrop";

    public static string MaterialPath(string name) => Path.Combine(Directory, name + ".material");

    public static string ModelPath(string name) => Path.Combine(Directory, name + ".staticModel");

    /// <param name="hasDisplay">The project has the screen of the battle.</param>
    public static IReadOnlyList<BattleArenaAssets> Write(
        IReadOnlyList<BattleArenaSource> arenas, VsExeConstants constants, BattleFlightConstants flight, bool hasDisplay)
    {
        ArgumentNullException.ThrowIfNull(arenas);
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(flight);
        if (arenas.Count == 0)
            return [];

        foreach (string directory in new[] { TitleScreenAssetWriter.ImagesDirectory, Directory })
            System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, directory));

        BattleArenaShot shot = BattleArenaCamera.Opening(constants);
        CutsceneAsset opening = BattleArenaCamera.BuildCutscene(OpeningName, constants, shot);
        Save(opening, opening.Id, OpeningName, OpeningPath);
        CutsceneAsset start = opening;
        if (hasDisplay)
        {
            // The game draws the display on every path of a round, the opening included (0x80057794).
            var steps = new SequenceCutsceneActionData();
            steps.Actions.Add(new OpenScreenCutsceneActionData { Target = BattleHudScreen.ScreenName });
            steps.Actions.Add(BattleArenaCamera.BuildCutscene(OpeningName, constants, shot).RootAction);
            start = new CutsceneAsset { Name = BattleStartName, RootAction = steps };
            Save(start, start.Id, BattleStartName, BattleStartPath);
        }

        var written = new List<BattleArenaAssets>();
        foreach (BattleArenaSource arena in arenas)
        {
            string ground = GroundName(arena.Number);
            Guid groundMaterial = WriteMaterial(ground, arena.Ground, disableFog: false);
            Guid groundModel = WriteModel(BattleArenaModels.Ground(constants, arena.Ground.Width, ground, groundMaterial));

            string backdrop = BackdropName(arena.Number);
            PsxImageDecoder.RgbaImage backdropImage = BattleArenaImages.Backdrop(arena);
            Guid backdropMaterial = WriteMaterial(backdrop, backdropImage, disableFog: true);
            Guid backdropModel = WriteModel(BattleArenaModels.Backdrop(constants, backdropImage.Height, backdrop, backdropMaterial));

            var assets = new BattleArenaAssets(arena, groundModel, backdropModel, BattleArenaModels.BackdropDistance(constants), opening.Id);
            written.Add(assets);

            string name = BattleArenas.WorldName(arena.Number);
            World world = BattleArenaWorlds.Build(arena, constants, name, BattleArenas.WorldPath(arena.Number));
            world.StartupCutsceneAssetId = start.Id;
            Entity camera = BattleArenaCamera.BuildEntity(name, constants, shot);
            world.GameplayProxyClassName = typeof(BattleScript).FullName;
            // The two fighters that start; the battle changes them.
            BattleArenaCamera.AddCombatFraming(camera, flight, BattleGameplayMode.FighterName(0), BattleGameplayMode.FighterName(BattleSeats.TeamSize));
            EditorWorldWriter.SaveWorld(world, [camera, .. assets.BuildScenery(name), .. BattleArenaLimits.Build(name, flight),
                .. BattleArenaCloudWriter.BuildEntities(name, arena.Number, flight)]);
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
