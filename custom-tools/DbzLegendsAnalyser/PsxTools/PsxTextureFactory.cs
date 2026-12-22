using Microsoft.Xna.Framework.Graphics;

namespace PsxTools;

/// <summary>
/// Builds a MonoGame Texture2D from <see cref="PsxImageDecoder.DecodeToRgba"/>.
/// The decoding itself lives in PsxFormats, which has no MonoGame (ADR-0001).
/// </summary>
public static class PsxTextureFactory
{
    public static Texture2D DecodeToTexture2D(
        GraphicsDevice graphicsDevice,
        ReadOnlySpan<byte> raw,
        PsxImageDecoder.PsxImageLayout layout,
        PsxImageDecoder.PsxImageFormat fmt,
        PsxImageDecoder.PsxClut? clut = null,
        int paletteIndex = 0)
    {
        PsxImageDecoder.RgbaImage image = PsxImageDecoder.DecodeToRgba(raw, layout, fmt, clut, paletteIndex);
        var texture = new Texture2D(graphicsDevice, image.Width, image.Height, false, SurfaceFormat.Color);
        texture.SetData(image.Rgba);
        return texture;
    }
}
