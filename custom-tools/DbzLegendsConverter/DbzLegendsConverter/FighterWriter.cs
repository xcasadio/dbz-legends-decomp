using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the fighters under <see cref="EngineEnvironment.ProjectPath"/>, with the engine's own writers: one folder per
/// archive, named with its file code. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class FighterWriter
{
    public const string Directory = "Fighters";

    /// <summary>A path without its extension, relative to the project.</summary>
    public static string PathOf(string code, string name) => Path.Combine(Directory, code, name);

    /// <summary>The numbers are those of the archive.</summary>
    public static string SpriteName(string code, FighterPicture picture)
        => $"{code}-view{picture.View}-image{picture.Frame.Image}-group{picture.Frame.Group}";

    public static void Write(IReadOnlyList<FighterSource> fighters)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        foreach (FighterSource fighter in fighters)
        {
            System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, Directory, fighter.Code));
            WriteSprites(fighter);
        }
    }

    /// <summary>The sheet and its sprites. A picture shown at two places gives two sprites on the same pixels.</summary>
    private static IReadOnlyDictionary<string, Guid> WriteSprites(FighterSource fighter)
    {
        FighterSheet sheet = FighterSheet.Build(fighter);
        Guid texture = TitleScreenAssetWriter.WriteTexture(sheet.Image, fighter.Code, Path.Combine(Directory, fighter.Code));

        var sprites = new Dictionary<string, Guid>();
        foreach (FighterPicture picture in fighter.Animations.SelectMany(animation => animation.Views).SelectMany(view => view))
        {
            string name = SpriteName(fighter.Code, picture);
            if (sprites.ContainsKey(name))
                continue;

            string path = PathOf(fighter.Code, name + ".sprite");
            var sprite = new SpriteData(Ids.For("sprite:" + path))
            {
                Name = name,
                SpriteSheetAssetId = texture,
                PositionInTexture = sheet.Place(picture),
                // The ground point under the fighter, from the top-left corner of the picture.
                Origin = new Point(FighterArchiveLoader.LocalOrigin - picture.Group.LocalX, FighterArchiveLoader.LocalOrigin - picture.Group.LocalY),
            };
            Save(sprite, sprite.Id, name, path);
            sprites.Add(name, sprite.Id);
        }

        return sprites;
    }

    private static void Save(object asset, Guid id, string name, string relativePath)
    {
        EditorAssetWriterService.SaveAsset(relativePath, asset);
        EditorAssetCatalogService.Add(id, name, relativePath);
    }
}
