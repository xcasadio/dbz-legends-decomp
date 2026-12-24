using CasaEngine.EditorServices;
using CasaEngine.Framework.Assets.Sprites;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>One picture that will be a sprite, under its name.</summary>
public sealed record SheetPicture(string Name, PsxImageDecoder.RgbaImage Image);

/// <summary>Several pictures in one image, in rows, with one transparent pixel between them.</summary>
public sealed record SpriteSheet(PsxImageDecoder.RgbaImage Image, IReadOnlyDictionary<string, Rectangle> Places)
{
    // So that none shows an edge of its neighbour.
    private const int Gap = 1;

    /// <summary>Places the pictures in their order, from left to right, on a new row when the width is full.</summary>
    /// <param name="maximumWidth">In pixels. A larger picture has its own row.</param>
    public static SpriteSheet Pack(IReadOnlyList<SheetPicture> pictures, int maximumWidth)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        var places = new Dictionary<string, Rectangle>(pictures.Count);
        int x = 0, y = 0, rowHeight = 0, width = 0;
        foreach (SheetPicture picture in pictures)
        {
            if (x > 0 && x + picture.Image.Width > maximumWidth)
            {
                x = 0;
                y += rowHeight + Gap;
                rowHeight = 0;
            }

            places.Add(picture.Name, new Rectangle(x, y, picture.Image.Width, picture.Image.Height));
            width = Math.Max(width, x + picture.Image.Width);
            rowHeight = Math.Max(rowHeight, picture.Image.Height);
            x += picture.Image.Width + Gap;
        }

        int height = y + rowHeight;
        var rgba = new byte[width * height * 4];
        foreach (SheetPicture picture in pictures)
        {
            Rectangle place = places[picture.Name];
            for (int row = 0; row < place.Height; row++)
                picture.Image.Rgba.AsSpan(row * place.Width * 4, place.Width * 4).CopyTo(rgba.AsSpan(((place.Y + row) * width + place.X) * 4));
        }

        return new SpriteSheet(new PsxImageDecoder.RgbaImage(width, height, rgba), places);
    }

    /// <summary>Writes the image and one sprite per picture, whose origin is its top left corner.</summary>
    public void Write(string name)
    {
        Guid texture = TitleScreenAssetWriter.WriteTexture(Image, name);
        foreach ((string sprite, Rectangle place) in Places)
        {
            string path = Path.Combine(TitleScreenAssetWriter.SpritesDirectory, sprite + ".sprite");
            var data = new SpriteData(Ids.For("sprite:" + path)) { Name = sprite, SpriteSheetAssetId = texture, PositionInTexture = place };
            EditorAssetWriterService.SaveAsset(path, data);
            EditorAssetCatalogService.Add(data.Id, sprite, path);
        }
    }
}
