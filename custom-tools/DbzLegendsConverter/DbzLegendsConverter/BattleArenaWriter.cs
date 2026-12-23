using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Materials.Runtime;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the battle arenas under <see cref="EngineEnvironment.ProjectPath"/>, with the engine's own writers. The catalog
/// is not saved here: the project writer saves it once.
/// </summary>
public static class BattleArenaWriter
{
    public const string Directory = "Arenas";

    public static string GroundName(int arena) => $"arena-{arena}-ground";

    public static string BackdropName(int arena) => $"arena-{arena}-backdrop";

    public static string MaterialPath(string name) => Path.Combine(Directory, name + ".material");

    public static void Write(IReadOnlyList<BattleArenaSource> arenas, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(arenas);
        ArgumentNullException.ThrowIfNull(constants);

        foreach (string directory in new[] { TitleScreenAssetWriter.ImagesDirectory, Directory })
            System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, directory));

        foreach (BattleArenaSource arena in arenas)
        {
            WriteMaterial(GroundName(arena.Number), BattleArenaImages.ShownGround(arena, constants));
            WriteMaterial(BackdropName(arena.Number), BattleArenaImages.ShownBackdrop(arena, constants));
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

    private static void Save(object asset, Guid id, string name, string relativePath)
    {
        EditorAssetWriterService.SaveAsset(relativePath, asset);
        EditorAssetCatalogService.Add(id, name, relativePath);
    }
}
