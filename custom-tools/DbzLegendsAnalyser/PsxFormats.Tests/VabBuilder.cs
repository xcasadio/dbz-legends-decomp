using System.Buffers.Binary;

namespace PsxFormats.Tests;

/// <summary>Makes small VAB banks for the tests: no sound of the game enters the repository.</summary>
internal static class VabBuilder
{
    /// <summary>One tone, as (program, center note, fine tune, min note, max note, adsr1, adsr2, sample).</summary>
    public readonly record struct Tone(
        int Program, int CenterNote = 60, int FineTune = 0, int MinNote = 0, int MaxNote = 127, ushort Adsr1 = 0x000F, ushort Adsr2 = 0x1FC0,
        int Sample = 1, int Volume = 127, int Pan = 64, int Mode = 0, int Priority = 0, int BendDown = 2, int BendUp = 2);

    /// <summary>The header of a bank, which its samples follow. The tones must be sorted by program.</summary>
    public static byte[] Header(IReadOnlyList<Tone> tones, params byte[][] samples)
    {
        int[] programs = tones.Select(tone => tone.Program).Distinct().ToArray();
        int sizeTable = 0x820 + programs.Length * 512;
        var header = new byte[sizeTable + 512];
        "pBAV"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4), 6);
        Write16(0x12, programs.Length);
        Write16(0x14, tones.Count);
        Write16(0x16, samples.Length);
        header[0x18] = 127;
        header[0x19] = 64;
        for (int page = 0; page < programs.Length; page++)
        {
            Tone[] own = tones.Where(tone => tone.Program == programs[page]).ToArray();
            int program = 0x20 + programs[page] * 16;
            header[program] = (byte)own.Length;
            header[program + 1] = 127;
            header[program + 4] = 64;
            for (int i = 0; i < own.Length; i++)
            {
                int at = 0x820 + page * 512 + i * 32;
                Tone tone = own[i];
                byte[] bytes =
                [
                    (byte)tone.Priority, (byte)tone.Mode, (byte)tone.Volume, (byte)tone.Pan, (byte)tone.CenterNote, (byte)tone.FineTune,
                    (byte)tone.MinNote, (byte)tone.MaxNote, 0, 0, 0, 0, (byte)tone.BendDown, (byte)tone.BendUp,
                ];
                bytes.CopyTo(header, at);
                Write16(at + 0x10, tone.Adsr1);
                Write16(at + 0x12, tone.Adsr2);
                Write16(at + 0x14, tone.Program);
                Write16(at + 0x16, tone.Sample);
            }
        }

        for (int i = 0; i < samples.Length; i++)
            Write16(sizeTable + (i + 1) * 2, samples[i].Length / 8);
        // A size without meaning after the last one, as in ABTL.B.
        if (samples.Length < 255)
            Write16(sizeTable + (samples.Length + 1) * 2, 0x7FFF);
        return header;

        void Write16(int offset, int value) => BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(offset), (ushort)value);
    }

    /// <summary>A bank whose samples start right after its header.</summary>
    public static byte[] Bank(IReadOnlyList<Tone> tones, params byte[][] samples)
        => [.. Header(tones, samples), .. samples.SelectMany(sample => sample)];

    /// <summary>One ADPCM block of filter 0 and shift 0, whose 28 points are <paramref name="nibble"/> x 4096.</summary>
    public static byte[] FlatBlock(int nibble, byte flags)
    {
        var block = new byte[16];
        block[1] = flags;
        block.AsSpan(2).Fill((byte)((nibble & 0xF) * 0x11));
        return block;
    }
}
