using System.Runtime.InteropServices;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>What the pictures of a primitive look like once their palette is applied.</summary>
/// <param name="IsBlended">By pixel, whether it mixes with what is behind it when the primitive is half transparent.</param>
/// <param name="IsLoaded">Every pixel and every colour was loaded.</param>
public sealed record ScenePicture(PsxImageDecoder.RgbaImage Image, bool[] IsBlended, bool IsLoaded);

/// <summary>The pictures and the palettes that the battle and a scene have loaded so far, where the game puts them.</summary>
public sealed class SceneVideoMemory
{
    private const int Width = 1024, Height = 512, SemiTransparent = 0x8000;

    private readonly ushort[] _words = new ushort[Width * Height];
    private readonly bool[] _isLoaded = new bool[Width * Height];

    /// <summary>Counts the changes: two pictures read at the same count from the same place are the same.</summary>
    public int Version { get; private set; }

    /// <summary>
    /// What the battle loads before any scene (main, VS.EXE @ 0x80062134): two pictures and 80 colours of CHR_DATA\EFF_AUTO.B,
    /// 304 colours of CHR_DATA\CH_EF_P0.B.
    /// </summary>
    public void LoadBattle(byte[] effects, byte[] palettes)
    {
        ArgumentNullException.ThrowIfNull(effects);
        Copy(640, 0, 64, Words(LzssDecompressor.Decompress(effects[0xA0..])));
        Copy(640, 256, 64, Words(LzssDecompressor.Decompress(effects[0x355C..])));
        Copy(0, 480, 0x50, Words(effects.AsSpan(0, 0xA0)));
        Copy(0, 483, 0x130, Words(palettes.AsSpan(0, 0x260)));
    }

    private static ushort[] Words(ReadOnlySpan<byte> bytes) => MemoryMarshal.Cast<byte, ushort>(bytes).ToArray();

    public void Apply(SceneStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        foreach (SceneTextureLoad load in step.Textures)
            Copy(load.X, load.Y, load.Width, load.Words);
        foreach (ScenePaletteRoll roll in step.PaletteRolls)
            Copy(roll.X, roll.Y, roll.Colors.Length, roll.Colors);
    }

    public void Copy(int left, int top, int width, ushort[] words)
    {
        ArgumentNullException.ThrowIfNull(words);
        for (int i = 0; i < words.Length; i++)
        {
            int at = (top + i / width) % Height * Width + (left + i % width) % Width;
            if (_isLoaded[at] && _words[at] == words[i])
                continue;
            (_words[at], _isLoaded[at]) = (words[i], true);
            Version++;
        }
    }

    /// <param name="page">The texture page of the primitive: its place, and 4, 8 or 16 bits per pixel.</param>
    /// <param name="palette">The place of its palette.</param>
    public ScenePicture Read(ushort page, ushort palette, int u, int v, int width, int height)
    {
        int left = (page & 0xF) * 64, top = (page >> 4 & 1) * 256, depth = page >> 7 & 3, paletteAt = (palette >> 6 & 0x1FF) * Width + (palette & 0x3F) * 16;
        var rgba = new byte[width * height * 4];
        var isBlended = new bool[width * height];
        bool isLoaded = true;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int column = u + x & 0xFF, at = (top + (v + y & 0xFF)) * Width + (left + (depth == 0 ? column / 4 : depth == 1 ? column / 2 : column)) % Width;
                isLoaded &= _isLoaded[at];
                ushort color = _words[at];
                if (depth < 2)
                {
                    int number = depth == 0 ? color >> column % 4 * 4 & 0xF : color >> column % 2 * 8 & 0xFF;
                    isLoaded &= _isLoaded[paletteAt + number];
                    color = _words[paletteAt + number];
                }

                // The colour 0 is not drawn at all.
                if (color == 0)
                    continue;
                isBlended[y * width + x] = (color & SemiTransparent) != 0;
                int pixel = (y * width + x) * 4;
                for (int channel = 0; channel < 3; channel++)
                    rgba[pixel + channel] = (byte)((color >> channel * 5 & 0x1F) * 255 / 31);
                rgba[pixel + 3] = 255;
            }
        }

        return new ScenePicture(new PsxImageDecoder.RgbaImage(width, height, rgba), isBlended, isLoaded);
    }
}
