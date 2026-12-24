using CasaEngine.EditorServices;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Hud;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the world where the display of a battle is tried: an arena without fighters, whose mode plays a battle written in
/// advance (<see cref="HudTrialMode"/>). The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class HudTrialWriter
{
    public const string Name = "battle-hud-trial";

    public static readonly string WorldPath = FighterWorldWriter.FilePath(Name, ".world");

    public static void Write(IReadOnlyList<BattleArenaAssets> arenas, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(arenas);
        ArgumentNullException.ThrowIfNull(constants);
        BattleArenaAssets arena = arenas.Single(assets => assets.Source.Number == FighterWorldWriter.DuelArena);

        var cutscene = new CutsceneAsset { Name = Name + "-start", RootAction = new OpenScreenCutsceneActionData { Target = BattleHudScreen.ScreenName } };
        string cutscenePath = Path.Combine("Cutscenes", cutscene.Name + ".cutscene");
        EditorAssetWriterService.SaveAsset(cutscenePath, cutscene);
        EditorAssetCatalogService.Add(cutscene.Id, cutscene.Name, cutscenePath);

        World world = BattleArenaWorlds.Build(arena.Source, constants, Name, WorldPath);
        world.GameplayProxyClassName = typeof(HudTrialScript).FullName;
        world.StartupCutsceneAssetId = cutscene.Id;
        EditorWorldWriter.SaveWorld(world, [BattleArenaCamera.BuildEntity(Name, constants, BattleArenaCamera.Opening(constants)), .. arena.BuildScenery(Name)]);
        EditorAssetCatalogService.Add(world.Id, Name, WorldPath);
    }
}
