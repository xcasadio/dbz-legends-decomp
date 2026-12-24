using CasaEngine.EditorServices;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the world where the auras, the effects and many ki blasts are seen together: an arena without fighters, with the framing
/// of a duel. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class KiAttackTrialWriter
{
    public const string Name = "ki-attacks";

    private const string CameraName = Name + "-camera";

    public static readonly string WorldPath = BattleEffectWriter.PathOf(Name, ".world");

    public static void Write(IReadOnlyList<BattleArenaAssets> arenas, VsExeConstants constants, BattleFlightConstants flight)
    {
        ArgumentNullException.ThrowIfNull(arenas);
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(flight);
        BattleArenaAssets arena = arenas.Single(assets => assets.Source.Number == FighterWorldWriter.DuelArena);
        BattleArenaShot shot = FighterWorldWriter.DuelShot(flight);
        string cameraPath = BattleEffectWriter.PathOf(CameraName, ".cutscene");
        CutsceneAsset camera = BattleArenaCamera.BuildCutscene(CameraName, constants, shot);
        EditorAssetWriterService.SaveAsset(cameraPath, camera);
        EditorAssetCatalogService.Add(camera.Id, CameraName, cameraPath);

        World world = BattleArenaWorlds.Build(arena.Source, constants, Name, WorldPath);
        world.GameplayProxyClassName = typeof(KiAttackTrialScript).FullName;
        world.StartupCutsceneAssetId = camera.Id;
        EditorWorldWriter.SaveWorld(world, [BattleArenaCamera.BuildEntity(Name, constants, shot), .. arena.BuildScenery(Name)]);
        EditorAssetCatalogService.Add(world.Id, Name, WorldPath);
    }
}
