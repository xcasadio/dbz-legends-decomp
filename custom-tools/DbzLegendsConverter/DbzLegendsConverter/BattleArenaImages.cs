using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The arena pictures, whole. The console never draws the last row and the last column of a quad, but here they continue
/// the drawing of their neighbours, so they are kept.
/// </summary>
public static class BattleArenaImages
{
    /// <summary>The two backdrop views side by side, the first one on the left.</summary>
    public static PsxImageDecoder.RgbaImage Backdrop(BattleArenaSource arena)
    {
        const int View = StgTxLoader.BackdropViewSize;
        const int Width = View * StgTxLoader.BackdropViewCount;
        const int RowBytes = View * 4;

        var rgba = new byte[Width * View * 4];
        for (int view = 0; view < StgTxLoader.BackdropViewCount; view++)
        {
            for (int y = 0; y < View; y++)
            {
                arena.Backdrop.Rgba.AsSpan((view * View + y) * RowBytes, RowBytes)
                    .CopyTo(rgba.AsSpan(y * Width * 4 + view * RowBytes));
            }
        }

        return new PsxImageDecoder.RgbaImage(Width, View, rgba);
    }
}
