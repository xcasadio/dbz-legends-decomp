using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// One sprite sheet with the pictures of a fighter, each one once and whole. The console never showed their last row and last
/// column, but these hold the drawing: the tip of a foot, of a tail or of a cape.
/// </summary>
public sealed class FighterSheet
{
    // The engine makes no larger texture.
    private const int MaximumHeight = 4096;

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
    /// One column per view, or more when it has many pictures, and one row per picture. Some poses have the same drawing in several views: it is only in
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
        int cellWidth = pictures.Max(picture => picture.Image.Width) + Gap;
        int cellHeight = pictures.Max(picture => picture.Image.Height) + Gap;
        int views = fighter.Animations.Max(animation => animation.Views.Count);
        int most = drawings.Select(drawing => drawing.First()).GroupBy(picture => picture.View).Max(view => view.Count());
        int rows = Math.Min(most, (MaximumHeight + Gap) / cellHeight);
        int viewColumns = (most + rows - 1) / rows;
        int columns = views * viewColumns;
        int width = columns * cellWidth - Gap;
        int height = rows * cellHeight - Gap;

        var rgba = new byte[width * height * 4];
        var places = new Dictionary<(int, int), Rectangle>();
        foreach (IGrouping<int, FighterPicture> view in drawings.Select(drawing => drawing.First()).GroupBy(picture => picture.View))
        {
            int index = 0;
            foreach (FighterPicture picture in view)
            {
                PsxImageDecoder.RgbaImage image = picture.Image;
                var place = new Rectangle((view.Key * viewColumns + index / rows) * cellWidth, index % rows * cellHeight, image.Width, image.Height);
                for (int y = 0; y < place.Height; y++)
                    image.Rgba.AsSpan(y * image.Width * 4, place.Width * 4).CopyTo(rgba.AsSpan(((place.Y + y) * width + place.X) * 4));

                foreach (FighterPicture same in drawings[Drawing(picture)])
                    places.Add((same.View, same.Frame.Image), place);
                index++;
            }
        }

        return new FighterSheet(new PsxImageDecoder.RgbaImage(width, height, rgba), places);
    }

    /// <summary>The same text for two pictures of the same size with the same pixels.</summary>
    private static string Drawing(FighterPicture picture)
        => $"{picture.Image.Width}x{picture.Image.Height}:{Convert.ToHexString(SHA256.HashData(picture.Image.Rgba))}";
}
