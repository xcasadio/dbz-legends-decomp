namespace PsxTools;

/// <summary>A decoded sample: 16 bit points, one channel.</summary>
/// <param name="LoopStart">Where a looped sample goes back to, in points; null for a sample played once.</param>
/// <param name="ClippedCount">Points brought back into 16 bits. Data that is not sound clips everywhere.</param>
public sealed record AdpcmSound(short[] Samples, int? LoopStart, int ClippedCount);

/// <summary>
/// Decodes the ADPCM samples of the PSX sound unit: blocks of 16 bytes, 28 points each. The filters are those of
/// psx-spx (https://psx-spx.consoledev.net/cdromformat/); the roundings and the unused headers follow the captures that
/// CasaEngine's PsxSpu is checked against (ADR-0084 of the engine), so both give the same points.
/// </summary>
public static class AdpcmDecoder
{
    public const int BlockSize = 16;
    public const int SamplesPerBlock = 28;

    private const int FlagEnd = 1;
    private const int FlagRepeat = 2;
    private const int FlagLoopStart = 4;

    private static readonly int[] OldFilter = [0, 60, 115, 98, 122];
    private static readonly int[] OlderFilter = [0, 0, -52, -55, -60];

    /// <summary>
    /// Decodes up to the first block marked as the end, or all of the data without such a block. A looped sample is
    /// followed for <paramref name="loopTurns"/> turns: like the console, the filter keeps the last two points across the
    /// jump, so the second turn can differ from the first one.
    /// </summary>
    /// <exception cref="InvalidDataException">The data is not made of whole blocks.</exception>
    public static AdpcmSound Decode(ReadOnlySpan<byte> data, int loopTurns = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(loopTurns, 1);
        if (data.Length % BlockSize != 0)
            throw new InvalidDataException($"An ADPCM sample of {data.Length} bytes is not made of blocks of {BlockSize}.");

        int blockCount = 0;
        int loopBlock = 0;
        bool isLooped = false;
        while (blockCount * BlockSize < data.Length)
        {
            int flags = data[blockCount * BlockSize + 1];
            if ((flags & FlagLoopStart) != 0)
                loopBlock = blockCount;
            blockCount++;
            if ((flags & FlagEnd) != 0)
            {
                isLooped = (flags & FlagRepeat) != 0;
                break;
            }
        }

        int loopLength = blockCount - loopBlock;
        int playedCount = isLooped ? checked(loopBlock + loopLength * loopTurns) : blockCount;
        var samples = new short[checked(playedCount * SamplesPerBlock)];
        int old = 0, older = 0, clipped = 0, position = 0;
        for (int played = 0; played < playedCount; played++)
        {
            int block = played < blockCount ? played : loopBlock + (played - blockCount) % loopLength;
            ReadOnlySpan<byte> bytes = data.Slice(block * BlockSize, BlockSize);
            int shift = 12 - (bytes[0] & 0xF);
            int filter = (bytes[0] >> 4) & 7;
            if (filter >= OldFilter.Length)
                filter = 0;

            for (int i = 0; i < SamplesPerBlock; i++)
            {
                int packed = bytes[2 + i / 2];
                int nibble = ((i & 1) == 0 ? packed << 28 : packed << 24) >> 28;
                int scaled = shift >= 0 ? nibble << shift : nibble < 0 ? -128 : 0;
                int value = scaled + (((old * OldFilter[filter] >> 5) + (older * OlderFilter[filter] >> 5)) >> 1);
                int sample = Math.Clamp(value, short.MinValue, short.MaxValue);
                if (sample != value)
                    clipped++;
                samples[position++] = (short)sample;
                older = old;
                old = sample;
            }
        }

        return new AdpcmSound(samples, isLooped ? loopBlock * SamplesPerBlock : null, clipped);
    }
}
