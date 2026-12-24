using CasaEngine.EditorServices;
using CasaEngine.Framework.Scene.Entities;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the entities the battles bring into an arena: one per fighter, and the shadow. The catalog is not saved here: the
/// project writer saves it once.
/// </summary>
public static class BattleFighterWriter
{
    // Where the ids of the components come from.
    private const string Owner = "battle";

    public static string FilePath(string name) => FighterWorldWriter.FilePath(name, ".entity");

    public static void Write(IReadOnlyList<FighterSource> fighters, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(constants);
        // The same for all, so that the nearer fighter is drawn in front.
        float depthOffset = FighterWorldWriter.DepthOffset(
            fighters.Max(fighter => FlightTrialWriter.RowsBelowGroundPoint(fighter, FlightTrialWriter.MeleeName)), constants, MathHelper.ToRadians((float)FlightTrialWriter.SmallestSight));
        foreach (FighterSource fighter in fighters)
        {
            string name = BattleGameplayMode.FighterAsset(fighter.Code);
            Save(FlightTrialWriter.BuildFighter(Owner, name, fighter, FlightTrialWriter.Animations(fighter, FlightTrialWriter.MeleeName), Vector3.Zero, -Vector3.UnitZ, constants, depthOffset));
        }

        Save(FighterWorldWriter.BuildShadow(Owner, BattleGameplayMode.ShadowAsset, 0, 0, constants));
    }

    private static void Save(Entity entity)
    {
        string path = FilePath(entity.Name);
        EditorAssetWriterService.SaveAsset(path, entity);
        EditorAssetCatalogService.Add(entity.Id, entity.Name, path);
    }
}
