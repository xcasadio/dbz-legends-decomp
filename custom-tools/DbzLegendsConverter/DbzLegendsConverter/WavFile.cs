using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace DbzLegendsConverter;

/// <summary>Writes 16 bit PCM wave files.</summary>
public static class WavFile
{
    private const int HeaderSize = 44;

    /// <param name="samples">The points; left then right for two channels.</param>
    public static void Write(string path, ReadOnlySpan<short> samples, int channelCount, int sampleRate)
    {
        int dataSize = checked(samples.Length * sizeof(short));
        int frameSize = channelCount * sizeof(short);
        Span<byte> header = stackalloc byte[HeaderSize];
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], checked(HeaderSize - 8 + dataSize));
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1); // PCM
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], (short)channelCount);
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], sampleRate * frameSize);
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], (short)frameSize);
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], 16);
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], dataSize);

        using FileStream stream = File.Create(path);
        stream.Write(header);
        // The converter only runs on Windows: the points are already little-endian.
        stream.Write(MemoryMarshal.AsBytes(samples));
    }
}
