using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class AdpcmDecoderTests
{
    private const int SectorSize = 2048;

    // One point of 4096 then zeros: what follows is the answer of the filter alone, worked out by hand from
    // ((old x f0 >> 5) + (older x f1 >> 5)) >> 1.
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 3840, 3600)]
    [InlineData(2, 7360, 9897)]
    [InlineData(3, 6272, 6084)]
    [InlineData(4, 7808, 11044)]
    public void Each_filter_predicts_from_the_two_last_points(int filter, int second, int third)
    {
        var block = new byte[16];
        block[0] = (byte)(filter << 4);
        block[1] = 1;
        block[2] = 1;

        AdpcmSound sound = AdpcmDecoder.Decode(block);

        Assert.Equal(28, sound.Samples.Length);
        Assert.Equal([4096, (short)second, (short)third], sound.Samples[..3]);
        Assert.Equal((null, 0), (sound.LoopStart, sound.ClippedCount));
    }

    [Fact]
    public void The_low_half_of_a_byte_is_played_first_and_the_shift_divides()
    {
        var block = new byte[16];
        block[0] = 4;
        block[1] = 1;
        block[2] = 0x87;

        Assert.Equal([7 * 256, -8 * 256, 0], AdpcmDecoder.Decode(block).Samples[..3]);
    }

    [Fact]
    public void A_repeated_sample_gives_the_block_marked_as_its_loop_start()
    {
        byte[] data = [.. VabBuilder.FlatBlock(1, 0), .. VabBuilder.FlatBlock(2, 4), .. VabBuilder.FlatBlock(3, 0), .. VabBuilder.FlatBlock(4, 3)];

        AdpcmSound sound = AdpcmDecoder.Decode(data);

        Assert.Equal((4 * 28, (int?)28), (sound.Samples.Length, sound.LoopStart));
        Assert.Equal([1 * 4096, 2 * 4096, 3 * 4096, 4 * 4096], new[] { sound.Samples[27], sound.Samples[28], sound.Samples[83], sound.Samples[84] }.Select(s => (int)s));
    }

    [Fact]
    public void The_filter_keeps_its_last_points_across_the_loop_jump()
    {
        var silent = new byte[16];
        silent[0] = 0x10; // filter 1: each point is 15/16 of the previous one
        silent[1] = 4;
        byte[] data = [.. silent, .. VabBuilder.FlatBlock(1, 3)];

        short[] samples = AdpcmDecoder.Decode(data, loopTurns: 3).Samples;

        Assert.Equal(6 * 28, samples.Length);
        Assert.Equal([0, 4096, 3840, 4096, 3840], new[] { samples[0], samples[55], samples[56], samples[111], samples[112] }.Select(s => (int)s));
    }

    [Fact]
    public void A_sample_stops_at_its_first_end_block()
    {
        byte[] data = [.. VabBuilder.FlatBlock(1, 4), .. VabBuilder.FlatBlock(1, 1), .. VabBuilder.FlatBlock(1, 3)];

        AdpcmSound sound = AdpcmDecoder.Decode(data);

        Assert.Equal((56, (int?)null), (sound.Samples.Length, sound.LoopStart));
    }

    [Fact]
    public void A_point_over_16_bits_is_clipped_and_counted()
    {
        byte[] loud = VabBuilder.FlatBlock(7, 1);
        loud[0] = 0x10;

        AdpcmSound sound = AdpcmDecoder.Decode(loud);

        Assert.Equal(short.MaxValue, sound.Samples[^1]);
        Assert.InRange(sound.ClippedCount, 20, 27);
    }

    [Fact]
    public void A_partial_block_is_refused()
        => Assert.Throws<InvalidDataException>(() => AdpcmDecoder.Decode(new byte[24]));

    // Any wrong format would clip everywhere: these three files hold about 10 million points.
    [Fact]
    public void The_samples_of_the_disc_almost_never_clip()
    {
        int clipped = 0;
        long points = 0;
        foreach (string name in new[] { "ABTL.B", "ATB.B", "CHSE.B" })
        {
            byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("SOUND", name)));
            for (int at = 0; at < file.Length; at += SectorSize)
            {
                if (!file.AsSpan(at).StartsWith("pBAV"u8))
                    continue;
                foreach (ReadOnlyMemory<byte> sample in VabLoader.Read(file, at, at + 2 * SectorSize, name).Samples)
                {
                    AdpcmSound sound = AdpcmDecoder.Decode(sample.Span);
                    clipped += sound.ClippedCount;
                    points += sound.Samples.Length;
                }
            }
        }

        Assert.InRange(points, 10_000_000, 10_500_000);
        Assert.InRange(clipped, 0, 9);
    }

    [Fact]
    public void Sample_2_of_bank_47_of_CHSE_B_stops_before_its_announced_size()
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("SOUND", "CHSE.B")));
        int at = 46 * 62 * SectorSize;
        ReadOnlyMemory<byte> sample = VabLoader.Read(file, at, at + 2 * SectorSize, "CHSE.B, bank 47").Samples[1];

        Assert.InRange(AdpcmDecoder.Decode(sample.Span).Samples.Length, 28, sample.Length / 16 * 28 - 28);
    }
}
