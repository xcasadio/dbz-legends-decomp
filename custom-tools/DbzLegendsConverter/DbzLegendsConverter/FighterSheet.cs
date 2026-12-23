using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// One sprite sheet with the pictures of a fighter, each one once. The console gives a sprite the texture coordinates 0 to
/// size - 1, both edges included, so the last row and the last column are never drawn; they are removed here.
/// </summary>
public sealed class FighterSheet
{
    // One transparent pixel between two pictures, so that none shows an edge of its neighbour.
    private const int Gap = 1;

    private readonly IReadOnlyDictionary<(int View, int Image), Rectangle> _places;

    private FighterSheet(PsxImageDecoder.RgbaImage image, IReadOnlyDictionary<(int, int), Rectangle> places)
    {
        Image = image;
        _places = places;
    }

    public PsxImageDecoder.RgbaImage Image { get; }

    /// <summary>The rectangle of a picture in the sheet.</summary>
    public Rectangle Place(FighterPicture picture) => _places[(picture.View, picture.Frame.Image)];

    /// <summary>
    /// One column per view, one row per picture of the view. Some poses have the same drawing in several views: it is only in
    /// the column of the first one.
    /// </summary>
    public static FighterSheet Build(FighterSource fighter)
    {
        ArgumentNullException.ThrowIfNull(fighter);

        FighterPicture[] pictures = fighter.Animations
            .SelectMany(animation => animation.Views)
            .SelectMany(view => view)
            .DistinctBy(picture => (picture.View, picture.Frame.Image))
            .ToArray();
        ILookup<string, FighterPicture> drawings = pictures.ToLookup(Drawing);
        int cellWidth = pictures.Max(picture => picture.Image.Width - 1) + Gap;
        int cellHeight = pictures.Max(picture => picture.Image.Height - 1) + Gap;
        int columns = fighter.Animations.Max(animation => animation.Views.Count);
        int rows = drawings.Select(drawing => drawing.First()).GroupBy(picture => picture.View).Max(view => view.Count());
        int width = columns * cellWidth - Gap;
        int height = rows * cellHeight - Gap;

        var rgba = new byte[width * height * 4];
        var places = new Dictionary<(int, int), Rectangle>();
        foreach (IGrouping<int, FighterPicture> view in drawings.Select(drawing => drawing.First()).GroupBy(picture => picture.View))
        {
            int row = 0;
            foreach (FighterPicture picture in view)
            {
                PsxImageDecoder.RgbaImage image = picture.Image;
                var place = new Rectangle(view.Key * cellWidth, row * cellHeight, image.Width - 1, image.Height - 1);
                for (int y = 0; y < place.Height; y++)
                    image.Rgba.AsSpan(y * image.Width * 4, place.Width * 4).CopyTo(rgba.AsSpan(((place.Y + y) * width + place.X) * 4));

                foreach (FighterPicture same in drawings[Drawing(picture)])
                    places.Add((same.View, same.Frame.Image), place);
                row++;
            }
        }

        return new FighterSheet(new PsxImageDecoder.RgbaImage(width, height, rgba), places);
    }

    /// <summary>The same text for two pictures of the same size with the same pixels.</summary>
    private static string Drawing(FighterPicture picture)
        => $"{picture.Image.Width}x{picture.Image.Height}:{Convert.ToHexString(SHA256.HashData(picture.Image.Rgba))}";
}
