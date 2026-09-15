using System;
using PsxSdkMonogame;

namespace DbzLegendsRemaster.Validation;

// JUSTIFICATION: backend MonoGame only
// RELATION: writes a VRAM window as an uncompressed 24-bit BMP so a frame can be looked at rather
// than inferred from a count. Shared by the diagnostics that dump frames -- SelectIntroDiagnostic
// (--diag-select, --diag-options, --diag-saveload) and VsBootDiagnostic (--diag-vs) -- so the pixel
// conversion exists once.
internal static class VramBmp
{
    internal static void Dump(int vx, int vy, int w, int h, string path)
    {
        int rowBytes = ((w * 3) + 3) & ~3;
        int pixelBytes = rowBytes * h;
        byte[] file = new byte[54 + pixelBytes];
        file[0] = (byte)'B';
        file[1] = (byte)'M';
        WriteI32(file, 2, file.Length);
        WriteI32(file, 10, 54);
        WriteI32(file, 14, 40);
        WriteI32(file, 18, w);
        WriteI32(file, 22, h);
        file[26] = 1;
        file[28] = 24;
        WriteI32(file, 34, pixelBytes);

        for (int y = 0; y < h; y++)
        {
            int dst = 54 + ((h - 1 - y) * rowBytes);
            for (int x = 0; x < w; x++)
            {
                ushort v = LibGpu.Vram[((vy + y) * 1024) + vx + x];
                file[dst + (x * 3) + 0] = (byte)(((v >> 10) & 0x1f) << 3);
                file[dst + (x * 3) + 1] = (byte)(((v >> 5) & 0x1f) << 3);
                file[dst + (x * 3) + 2] = (byte)((v & 0x1f) << 3);
            }
        }

        System.IO.File.WriteAllBytes(path, file);
        Console.WriteLine($"  ecrit {path}");
    }

    private static void WriteI32(byte[] b, int o, int v)
    {
        b[o] = (byte)v;
        b[o + 1] = (byte)(v >> 8);
        b[o + 2] = (byte)(v >> 16);
        b[o + 3] = (byte)(v >> 24);
    }
}
