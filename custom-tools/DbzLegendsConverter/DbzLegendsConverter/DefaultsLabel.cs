using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The label 初期設定 (default values) of the row the game does not have: 設定 and the frame come from the label 操作設定 of
/// the game, 初期 is drawn here in its place.
/// </summary>
/// <remarks>
/// The two characters are pixels of the font Yuji Boku (Copyright 2021 The Yuji Project Authors), thresholded at 14 pixels,
/// slanted by 0.25 and thickened by one pixel like the labels of the game. The font itself is not shipped. Its license, the
/// SIL Open Font License 1.1, goes with the generated project (<see cref="LicenseRelativePath"/>).
/// </remarks>
public static class DefaultsLabel
{
    public static readonly string LicenseRelativePath = Path.Combine("Licenses", "YujiBoku-OFL.txt");

    private const string LicenseResource = "YujiBoku-OFL.txt";

    /// <summary>The columns of 操作 in the label 操作設定. No ink crosses this limit.</summary>
    private const int DrawnWidth = 39;

    /// <summary>The first line of <see cref="Glyphs"/> in the label.</summary>
    private const int GlyphsTop = 2;

    private static readonly string[] Glyphs =
    {
        ".............##...........##..##......",
        ".............##...........##..########",
        "...............######...##########.###",
        ".........#########.###....##.##.##.##.",
        "...........###.######.....###########.",
        "..........#######.##.....##..####.##..",
        "..........####....##.....#####.#####..",
        "........########.###.....##.#####.##..",
        ".......##.##.##..##....#########..##..",
        "..........##.##.###......####.##.###..",
        ".........##.######......##.####.###...",
        ".........##....##...............###...",
    };

    /// <param name="sheet">The image that holds the labels of the rows.</param>
    /// <param name="left">Where the labels start in it.</param>
    /// <param name="buttonsTop">The top of 操作設定.</param>
    /// <param name="labelTops">The tops of all the labels, which share one frame.</param>
    /// <exception cref="InvalidDataException">The label is not the one the characters were drawn for.</exception>
    public static PsxImageDecoder.RgbaImage Build(
        PsxImageDecoder.RgbaImage sheet, int left, int buttonsTop, IReadOnlyList<int> labelTops, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(labelTops);

        var bounds = new Rectangle(0, 0, sheet.Width, sheet.Height);
        if (width <= DrawnWidth || height < GlyphsTop + Glyphs.Length
            || labelTops.Append(buttonsTop).Any(top => !bounds.Contains(new Rectangle(left, top, width, height))))
        {
            throw new InvalidDataException("SELECT.EXE: the labels of the options are outside their image, or too small.");
        }

        ReadOnlySpan<byte> Pixel(int top, int x, int y) => sheet.Rgba.AsSpan(((top + y) * sheet.Width + left + x) * 4, 4);

        // The frame has the colour of the ink.
        byte[] ink = Pixel(buttonsTop, 0, 0).ToArray();
        bool IsInk(int top, int x, int y) => Pixel(top, x, y).SequenceEqual(ink);

        byte[] rgba = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
            sheet.Rgba.AsSpan(((buttonsTop + y) * sheet.Width + left) * 4, width * 4).CopyTo(rgba.AsSpan(y * width * 4));

        for (int line = 0; line < Glyphs.Length; line++)
        {
            int y = GlyphsTop + line;
            if (IsInk(buttonsTop, DrawnWidth - 1, y) || IsInk(buttonsTop, DrawnWidth, y))
                throw new InvalidDataException($"SUB\\USAGI.B: 操作 and 設定 are not apart at column {DrawnWidth} of their label.");

            for (int x = 1; x < DrawnWidth; x++)
            {
                Span<byte> target = rgba.AsSpan((y * width + x) * 4, 4);
                if (x < Glyphs[line].Length && Glyphs[line][x] == '#')
                {
                    ink.CopyTo(target);
                }
                else if (IsInk(buttonsTop, x, y))
                {
                    // What is behind the ink: another label shows it, or else the pixels before it.
                    int source = labelTops.Where(top => !IsInk(top, x, y)).DefaultIfEmpty(-1).First();
                    int before = x - 1;
                    while (source < 0 && before > 0 && labelTops.All(top => IsInk(top, before, y)))
                        before--;
                    if (source >= 0)
                        Pixel(source, x, y).CopyTo(target);
                    else
                        Pixel(labelTops.First(top => !IsInk(top, before, y)), before, y).CopyTo(target);
                }
            }
        }

        return new PsxImageDecoder.RgbaImage(width, height, rgba);
    }

    /// <summary>Writes the copyright and the license of the font in the project folder.</summary>
    public static void WriteLicense(string projectDirectory)
    {
        string path = Path.Combine(projectDirectory, LicenseRelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using Stream license = typeof(DefaultsLabel).Assembly.GetManifestResourceStream(LicenseResource)!;
        using FileStream file = File.Create(path);
        license.CopyTo(file);
    }
}
