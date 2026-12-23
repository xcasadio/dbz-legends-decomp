using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the images and the sprites of the options screens, of the mode menu and of the VS screens with the engine's own writers, like
/// <see cref="TitleScreenAssetWriter"/>. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class OptionsAssetWriter
{
    /// <returns>The textures by the name of their image, for the sprites of a menu that shares them.</returns>
    public static IReadOnlyDictionary<string, Guid> Write(OptionsScreenSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        IReadOnlyDictionary<string, Guid> textures = WriteImages(source.Images);
        DefaultsLabel.WriteLicense(EngineEnvironment.ProjectPath);
        WriteSprites(source.Sprites, textures);
        return textures;
    }

    /// <param name="shared">What <see cref="Write(OptionsScreenSource)"/> returned: the panel is on an image of the options screen.</param>
    public static void Write(ModeSelectSource source, IReadOnlyDictionary<string, Guid> shared)
    {
        ArgumentNullException.ThrowIfNull(source);

        WriteSprites(source.Sprites, WriteImages(source.Images).Concat(shared).ToDictionary(texture => texture.Key, texture => texture.Value));
    }

    /// <summary>The images and the sprites of a menu that shares nothing with the others.</summary>
    public static void Write(IReadOnlyList<OptionsImage> images, IReadOnlyList<OptionsSprite> sprites)
    {
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(sprites);

        WriteSprites(sprites, WriteImages(images));
    }

    private static IReadOnlyDictionary<string, Guid> WriteImages(IEnumerable<OptionsImage> images)
    {
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenAssetWriter.ImagesDirectory));
        return images.ToDictionary(image => image.Name, image => TitleScreenAssetWriter.WriteTexture(image.Pixels, image.Name));
    }

    private static void WriteSprites(IEnumerable<OptionsSprite> sprites, IReadOnlyDictionary<string, Guid> textureIds)
    {
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenAssetWriter.SpritesDirectory));
        foreach (OptionsSprite sprite in sprites)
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
