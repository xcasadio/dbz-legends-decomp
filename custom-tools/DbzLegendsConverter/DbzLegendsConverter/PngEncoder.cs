using System.Buffers.Binary;
using System.IO.Compression;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// Writes an RGBA image as a PNG (8-bit RGBA, no filter, zlib stream). The engine only writes PNGs from a GPU texture
/// (<c>Texture2D.SaveAsPng</c>), and the converter has no graphics device; .NET's ZLibStream does the compression, so
/// no package is added. The output depends only on the pixels: two runs give the same bytes.
/// </summary>
public static class PngEncoder
{
    private static readonly byte[] Signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly uint[] CrcTable = BuildCrcTable();

    public static void Write(string path, PsxImageDecoder.RgbaImage image)
    {
        using FileStream stream = File.Create(path);
        Write(stream, image);
    }

    public static void Write(Stream stream, PsxImageDecoder.RgbaImage image)
    {
        if (image.Width <= 0 || image.Height <= 0 || image.Rgba.Length != image.Width * image.Height * 4)
            throw new ArgumentException($"Invalid RGBA image {image.Width}x{image.Height} with {image.Rgba.Length} bytes.", nameof(image));

        stream.Write(Signature);

        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0), image.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), image.Height);
        header[8] = 8;  // bit depth
        header[9] = 6;  // colour type: truecolour with alpha
        header[10] = 0; // compression: deflate
        header[11] = 0; // filter method
        header[12] = 0; // interlace: none
        WriteChunk(stream, "IHDR", header);

        using (var compressed = new MemoryStream())
        {
            using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
            {
                int rowBytes = image.Width * 4;
                for (int y = 0; y < image.Height; y++)
                {
                    zlib.WriteByte(0); // filter type: none
                    zlib.Write(image.Rgba, y * rowBytes, rowBytes);
                }
            }

            WriteChunk(stream, "IDAT", compressed.ToArray());
        }

        WriteChunk(stream, "IEND", Array.Empty<byte>());
    }

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        Span<byte> word = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(word, data.Length);
        stream.Write(word);

        byte[] typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);

        uint crc = 0xFFFFFFFFu;
        crc = UpdateCrc(crc, typeBytes);
        crc = UpdateCrc(crc, data);
        BinaryPrimitives.WriteUInt32BigEndian(word, crc ^ 0xFFFFFFFFu);
        stream.Write(word);
    }

    // CRC-32 of the PNG specification (ISO 3309, polynomial 0xEDB88320, reflected).
    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (byte b in bytes)
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }

        return table;
    }
}
