using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Models;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the three models of the aura and one material per colour under <see cref="EngineEnvironment.ProjectPath"/>. The
/// catalog is not saved here: the project writer saves it once.
/// </summary>
public static class AuraWriter
{
    /// <summary>A path without its extension, relative to the project.</summary>
    public static string PathOf(string name) => Path.Combine(BattleEffectWriter.Directory, name);

    public static string MaterialName(int color) => $"aura-color-{color}";

    /// <returns>The ids of the materials by colour, then those of the three models.</returns>
    public static (Guid[] Materials, Guid Motion, Guid Trail, Guid Upright) Write(AuraSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, BattleEffectWriter.Directory));
        Guid[] materials = source.Pictures.Select((picture, color) =>
        {
            string name = MaterialName(color);
            var material = new MaterialAsset("unlit-texture") { Name = name, SamplerStateName = "PointClamp", BlendStateName = "Additive" };
            material.SetPropertyValue("base_color_texture", MaterialValue.FromTextureId(
                TitleScreenAssetWriter.WriteTexture(picture, name + "-picture", BattleEffectWriter.Directory)));
            // The fog would be added to what is behind.
            material.SetPropertyValue("disable_fog", MaterialValue.FromBoolean(true));
            Save(material, material.Id, name, ".material");
            return material.Id;
        }).ToArray();

        // The game chooses the colour of each fighter; the models show the first one.
        return (materials, SaveModel(AuraModels.Motion(source, materials[0])), SaveModel(AuraModels.Trail(source, materials[0])),
            SaveModel(AuraModels.Upright(source, materials[0])));
    }

    private static Guid SaveModel(StaticModel model)
    {
        Save(model, model.Id, model.Name, ".staticModel");
        return model.Id;
    }

    private static void Save(object asset, Guid id, string name, string extension)
    {
        string path = PathOf(name) + extension;
        EditorAssetWriterService.SaveAsset(path, asset);
        EditorAssetCatalogService.Add(id, name, path);
    }
}
