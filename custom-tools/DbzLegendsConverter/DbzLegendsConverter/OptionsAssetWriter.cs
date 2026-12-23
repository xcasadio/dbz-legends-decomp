using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the images and the sprites of the options screens with the engine's own writers, like
/// <see cref="TitleScreenAssetWriter"/>. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class OptionsAssetWriter
{
    public static void Write(OptionsScreenSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenAssetWriter.ImagesDirectory));
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenAssetWriter.SpritesDirectory));

        Dictionary<string, Guid> textureIds = source.Images.ToDictionary(
            image => image.Name, image => TitleScreenAssetWriter.WriteTexture(image.Pixels, image.Name));

        DefaultsLabel.WriteLicense(EngineEnvironment.ProjectPath);

        foreach (OptionsSprite sprite in source.Sprites)
        {
            string relativePath = Path.Combine(TitleScreenAssetWriter.SpritesDirectory, sprite.Name + ".sprite");
            var spriteData = new SpriteData(Ids.For("sprite:" + relativePath))
            {
                Name = sprite.Name,
                SpriteSheetAssetId = textureIds[sprite.ImageName],
                PositionInTexture = sprite.Source,
            };

            EditorAssetWriterService.SaveAsset(relativePath, spriteData);
            EditorAssetCatalogService.Add(spriteData.Id, sprite.Name, relativePath);
        }
    }
}
