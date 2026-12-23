using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The pictures of an effect side by side, in cells of the same size, with the origin of the effect in the middle of each cell.
/// </summary>
/// <param name="Image">Straight alpha. A transparent pixel is black.</param>
/// <param name="IsAdditive">The colours are to be added to what is behind.</param>
public sealed record BattleEffectSheet(PsxImageDecoder.RgbaImage Image, int CellCount, bool IsAdditive)
{
    // Around each picture, so that a smooth drawing shows no edge of the next cell.
    private const int Margin = 1;

    private const byte Half = 128;

    public int CellWidth => Image.Width / CellCount;

    public int CellHeight => Image.Height;

    /// <param name="pictures">The picture of each cell, by place in the sequence of the effect.</param>
    /// <exception cref="InvalidDataException">A part uses a mix that the converter does not know.</exception>
    public static BattleEffectSheet Build(BattleEffect effect, EffectPictures sources, IReadOnlyList<int> pictures)
    {
        ArgumentNullException.ThrowIfNull(effect);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(pictures);

        PlacedPart[][] cells = pictures.Select(picture => effect.Sequence[picture].Select(part => new PlacedPart(part)).ToArray()).ToArray();
        int halfWidth = cells.SelectMany(cell => cell).Max(part => Math.Max(-part.Left, part.Right)) + Margin;
        int halfHeight = cells.SelectMany(cell => cell).Max(part => Math.Max(-part.Top, part.Bottom)) + Margin;
        int width = halfWidth * 2 * cells.Length;
        var rgba = new byte[width * halfHeight * 2 * 4];
        bool isAdditive = false;
        for (int cell = 0; cell < cells.Length; cell++)
        {
            // The first part is on top: drawn last.
            foreach (PlacedPart part in cells[cell].Reverse())
            {
                for (int y = part.Top; y < part.Bottom; y++)
                {
                    for (int x = part.Left; x < part.Right; x++)
                    {
                        ushort color = part.Color(sources, x, y);
                        if (color == 0)
                            continue;

                        Span<byte> pixel = rgba.AsSpan(((y + halfHeight) * width + cell * halfWidth * 2 + halfWidth + x) * 4, 4);
                        isAdditive |= Draw(effect.Name, pixel, color, part.Part.Mix);
                    }
                }
            }
        }

        return new BattleEffectSheet(new PsxImageDecoder.RgbaImage(width, halfHeight * 2, rgba), cells.Length, isAdditive);
    }

    /// <summary>The picture with its colours multiplied by their alpha.</summary>
    public PsxImageDecoder.RgbaImage Premultiplied()
    {
        var rgba = (byte[])Image.Rgba.Clone();
        for (int i = 0; i < rgba.Length; i += 4)
        {
            for (int channel = 0; channel < 3; channel++)
                rgba[i + channel] = (byte)(rgba[i + channel] * rgba[i + 3] / byte.MaxValue);
        }

        return new PsxImageDecoder.RgbaImage(Image.Width, Image.Height, rgba);
    }

    /// <returns>True when the colour is added.</returns>
    private static bool Draw(string effect, Span<byte> pixel, ushort color, int mix)
    {
        ReadOnlySpan<byte> source = [Channel(color), Channel(color >> 5), Channel(color >> 10)];
        bool isTranslucent = (color & 0x8000) != 0;
        if (!isTranslucent)
        {
            source.CopyTo(pixel);
            pixel[3] = byte.MaxValue;
            return false;
        }

        switch (mix)
        {
            case 0 when pixel[3] == 0:
                source.CopyTo(pixel);
                pixel[3] = Half;
                return false;
            case 1:
                for (int channel = 0; channel < source.Length; channel++)
                    pixel[channel] = (byte)Math.Min(byte.MaxValue, pixel[channel] + source[channel]);
                pixel[3] = byte.MaxValue;
                return true;
            default:
                throw new InvalidDataException($"Effect '{effect}': the translucency {mix} of a part is not known here.");
        }
    }

    private static byte Channel(int color) => (byte)((color & 0x1F) * byte.MaxValue / 0x1F);

    /// <summary>A part turned and scaled around the origin of the effect.</summary>
    private readonly struct PlacedPart
    {
        private readonly double _sin, _cos;

        public PlacedPart(BattleEffectPart part)
        {
            Part = part;
            // Rounded, so that a quarter turn is exact.
            (double sin, double cos) = Math.SinCos(part.Sprite.Rotation * Math.Tau / KiAttackConstants.One);
            (_sin, _cos) = (Math.Round(sin, 9), Math.Round(cos, 9));

            (double X, double Y)[] corners = [Corner(0, 0), Corner(1, 0), Corner(0, 1), Corner(1, 1)];
            Left = (int)Math.Floor(corners.Min(corner => corner.X));
            Right = (int)Math.Ceiling(corners.Max(corner => corner.X));
            Top = (int)Math.Floor(corners.Min(corner => corner.Y));
            Bottom = (int)Math.Ceiling(corners.Max(corner => corner.Y));
        }

        public BattleEffectPart Part { get; }
        public int Left { get; }
        public int Right { get; }
        public int Top { get; }
        public int Bottom { get; }

        private double ScaleX => Part.Sprite.ScaleX / (double)SpriteGroupPart.NoScale;

        private double ScaleY => Part.Sprite.ScaleY / (double)SpriteGroupPart.NoScale;

        private int LocalX => Part.Sprite.LocalX - FighterArchiveLoader.LocalOrigin;

        private int LocalY => Part.Sprite.LocalY - FighterArchiveLoader.LocalOrigin;

        /// <summary>The colour of the console in the middle of a pixel; 0 where the part shows nothing.</summary>
        public ushort Color(EffectPictures sources, int x, int y)
        {
            double centerX = x + 0.5, centerY = y + 0.5;
            int column = (int)Math.Floor((centerX * _cos + centerY * _sin) / ScaleX) - LocalX;
            int row = (int)Math.Floor((centerY * _cos - centerX * _sin) / ScaleY) - LocalY;
            SpriteGroupPart sprite = Part.Sprite;
            if (column < 0 || row < 0 || column >= sprite.Width || row >= sprite.Height)
                return 0;

            // The console wraps the coordinates of a page.
            const int size = EffectPictureLoader.Size;
            byte[] page = Part.Page == EffectPictureLoader.TexturePage ? sources.First : sources.Second;
            int number = page[(sprite.V + row) % size * size + (sprite.U + column) % size];
            return sources.Palettes.GetPalette(Part.Palette)[number];
        }

        private (double X, double Y) Corner(int right, int bottom)
        {
            double x = (LocalX + right * Part.Sprite.Width) * ScaleX, y = (LocalY + bottom * Part.Sprite.Height) * ScaleY;
            return (x * _cos - y * _sin, x * _sin + y * _cos);
        }
    }
}
