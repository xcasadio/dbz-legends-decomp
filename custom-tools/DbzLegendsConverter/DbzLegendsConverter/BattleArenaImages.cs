using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The arena pictures as the game shows them. The console gives a quad the texture coordinates 0 to size - 1, both edges
/// included, so the last row and the last column of each quad are never drawn; they are removed here.
/// </summary>
public static class BattleArenaImages
{
    /// <summary>The ground picture: 2x2 cells, without the last row and column of each cell.</summary>
    public static PsxImageDecoder.RgbaImage ShownGround(BattleArenaSource arena, VsExeConstants constants)
    {
        int shown = constants.GroundCellLastTexel;
        int stored = shown + 1;
        int cells = arena.Ground.Width / stored;
        return Pick(arena.Ground, shown * cells, shown * cells,
            (x, y) => (x + x / shown, y + y / shown));
    }

    /// <summary>The two backdrop views side by side, the first one on the left, without their last row and column.</summary>
    public static PsxImageDecoder.RgbaImage ShownBackdrop(BattleArenaSource arena, VsExeConstants constants)
    {
        int shown = constants.BackdropLastTexel;
        return Pick(arena.Backdrop, shown * StgTxLoader.BackdropViewCount, shown,
            (x, y) => (x % shown, y + x / shown * StgTxLoader.BackdropViewSize));
    }

    private static PsxImageDecoder.RgbaImage Pick(
        PsxImageDecoder.RgbaImage source, int width, int height, Func<int, int, (int X, int Y)> sourceOf)
    {
        var rgba = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                (int sourceX, int sourceY) = sourceOf(x, y);
                source.Rgba.AsSpan((sourceY * source.Width + sourceX) * 4, 4).CopyTo(rgba.AsSpan((y * width + x) * 4));
            }
        }

        return new PsxImageDecoder.RgbaImage(width, height, rgba);
    }
}
