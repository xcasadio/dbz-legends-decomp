using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Assets.Textures;
using Microsoft.Xna.Framework;
using SamplerState = Microsoft.Xna.Framework.Graphics.SamplerState;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>A sprite asset written for one TITLE.B sprite record.</summary>
/// <param name="Size">The size on the screen: that of the record, without what is out of the image.</param>
public sealed record TitleSpriteAsset(
    int GroupIndex,
    int SpriteIndex,
    Guid Id,
    string Name,
    string RelativePath,
    TitleBSprite Record,
    Point Size);

/// <summary>What <see cref="TitleScreenAssetWriter.Write"/> wrote: the textures by atlas index and the sprites.</summary>
public sealed record TitleScreenAssets(
    IReadOnlyDictionary<int, Guid> TextureIdsByAtlas,
    IReadOnlyList<TitleSpriteAsset> Sprites);

/// <summary>
/// Writes the title screen images and one sprite asset per TITLE.B sprite record, with the engine's own writers
/// (<see cref="EditorAssetWriterService"/>, <see cref="EditorAssetCatalogService"/>), under
/// <see cref="EngineEnvironment.ProjectPath"/>. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class TitleScreenAssetWriter
{
    public const string ImagesDirectory = "Images";
    public const string SpritesDirectory = "Sprites";

    // File names of the atlases, by index in TitleBLoader.AtlasEntryPairs.
    private static readonly string[] AtlasNames = { "title-background", "title-logo-ui", "title-memcard-messages" };

    // Group roles, by index in the TITLE.B group table: the order UpdateTitleScreen @ 0x80021E28 draws them in
    // (DbzLegendsRemaster/TITLE_EXE/TitleScreenTask.cs) and the names of the TITLE.B viewer.
    private static readonly string[] GroupNames = { "background-left", "background-right", "logo", "copyright", "press-start" };

    public static TitleScreenAssets Write(TitleScreenSource source, TitleExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(constants);

        var spriteSources = new List<(TitleBSpriteGroup Group, int SpriteIndex, TitleBSpriteSource Source)>();
        var usedAtlases = new SortedSet<int>();
        foreach (TitleBSpriteGroup group in source.Groups)
        {
            for (int spriteIndex = 0; spriteIndex < group.Sprites.Count; spriteIndex++)
            {
                if (!TitleBLoader.TryResolveSprite(group.Sprites[spriteIndex], source.Atlases, out TitleBSpriteSource spriteSource))
                    throw new InvalidDataException($"TITLE.B group {group.Index} sprite {spriteIndex} is in none of the decoded images.");

                spriteSources.Add((group, spriteIndex, spriteSource));
                usedAtlases.Add(IndexOf(source.Atlases, spriteSource.Atlas));
            }
        }

        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, ImagesDirectory));
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, SpritesDirectory));

        var textureIds = new Dictionary<int, Guid>();
        foreach (int atlasIndex in usedAtlases)
            textureIds[atlasIndex] = WriteTexture(source.Atlases[atlasIndex], AtlasNames[atlasIndex]);

        var sprites = new List<TitleSpriteAsset>(spriteSources.Count);
        foreach ((TitleBSpriteGroup group, int spriteIndex, TitleBSpriteSource spriteSource) in spriteSources)
        {
            TitleBSprite record = group.Sprites[spriteIndex];
            PsxImageDecoder.RgbaImage image = spriteSource.Atlas.Image;
            var drawn = new Rectangle(spriteSource.X, spriteSource.Y,
                Math.Min(record.Width, image.Width - spriteSource.X), Math.Min(record.Height, image.Height - spriteSource.Y));
            string name = $"title-{GroupName(group.Index)}-{spriteIndex}";
            string relativePath = Path.Combine(SpritesDirectory, name + ".sprite");

            var spriteData = new SpriteData(Ids.For("sprite:" + relativePath))
            {
                Name = name,
                SpriteSheetAssetId = textureIds[IndexOf(source.Atlases, spriteSource.Atlas)],
                PositionInTexture = WithoutStrayLines(image, drawn),
                // The quad's top-left corner sits at (localX - bias, localY - bias) from the group origin
                // (TitleExeConstants.LocalOriginBias, read from DrawSpriteGroup).
                Origin = new Point(constants.LocalOriginBias - record.LocalX, constants.LocalOriginBias - record.LocalY),
            };

            EditorAssetWriterService.SaveAsset(relativePath, spriteData);
            EditorAssetCatalogService.Add(spriteData.Id, name, relativePath);
            sprites.Add(new TitleSpriteAsset(group.Index, spriteIndex, spriteData.Id, name, relativePath, record, drawn.Size));
        }

        return new TitleScreenAssets(textureIds, sprites);
    }

    /// <summary>
    /// The rectangle without its last column or its last row when it is a stray line: all of it opaque and of one colour.
    /// The two left parts of the copyright end on the white of the empty half of the image. The console never shows the last
    /// column and the last row of a sprite, but they are kept when they belong to the drawing (author decision of 2026-12-23).
    /// </summary>
    public static Rectangle WithoutStrayLines(PsxImageDecoder.RgbaImage image, Rectangle sprite)
    {
        if (IsStrayLine(image, sprite with { X = sprite.Right - 1, Width = 1 }))
            sprite.Width--;
        if (IsStrayLine(image, sprite with { Y = sprite.Bottom - 1, Height = 1 }))
            sprite.Height--;
        return sprite;
    }

    private static bool IsStrayLine(PsxImageDecoder.RgbaImage image, Rectangle line)
    {
        uint Texel(int x, int y) => BitConverter.ToUInt32(image.Rgba, (y * image.Width + x) * 4);

        uint first = Texel(line.X, line.Y);
        if (image.Rgba[(line.Y * image.Width + line.X) * 4 + 3] != byte.MaxValue)
            return false;

        for (int y = line.Top; y < line.Bottom; y++)
        {
            for (int x = line.Left; x < line.Right; x++)
            {
                if (Texel(x, y) != first)
                    return false;
            }
        }

        return true;
    }

    private static Guid WriteTexture(TitleBAtlas atlas, string name) => WriteTexture(atlas.Image, name);

    /// <summary>Writes the PNG, its catalog entry and its <c>.texture</c> under <paramref name="directory"/>; returns the texture id.</summary>
    internal static Guid WriteTexture(PsxImageDecoder.RgbaImage image, string name, string directory = ImagesDirectory)
    {
        string pngRelativePath = Path.Combine(directory, name + ".png");
        PngEncoder.Write(Path.Combine(EngineEnvironment.ProjectPath, pngRelativePath), image);
        Guid pngId = Ids.For("png:" + pngRelativePath);
        EditorAssetCatalogService.Add(pngId, name + "-image", pngRelativePath);

        // OPEN POINT (tasks.md 2.2): Texture has no constructor taking its own id, so this id is a new Guid per run.
        string textureRelativePath = Path.Combine(directory, name + ".texture");
        var texture = new Texture(pngId, graphicsDevice: null)
        {
            Name = name,
            // Pixel art drawn at integer positions: nearest-neighbour, clamped at the atlas edges.
            PreferredSamplerState = SamplerState.PointClamp,
        };

        EditorAssetWriterService.SaveAsset(textureRelativePath, texture);
        EditorAssetCatalogService.Add(texture.Id, name, textureRelativePath);
        return texture.Id;
    }

    private static string GroupName(int groupIndex)
        => groupIndex < GroupNames.Length ? GroupNames[groupIndex] : $"group{groupIndex}";

    private static int IndexOf(IReadOnlyList<TitleBAtlas> atlases, TitleBAtlas atlas)
    {
        for (int i = 0; i < atlases.Count; i++)
        {
            if (ReferenceEquals(atlases[i], atlas))
                return i;
        }

        throw new ArgumentException("The atlas is not one of the source atlases.", nameof(atlas));
    }
}
