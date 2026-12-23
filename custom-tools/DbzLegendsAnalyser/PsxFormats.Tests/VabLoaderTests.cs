using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class VabLoaderTests
{
    private const int SectorSize = 2048;

    private static readonly byte[] SampleA = [.. VabBuilder.FlatBlock(1, 0), .. VabBuilder.FlatBlock(1, 1)];
    private static readonly byte[] SampleB = VabBuilder.FlatBlock(2, 1);

    private static byte[] MadeBank() => VabBuilder.Bank(
        [new(3, CenterNote: 57, FineTune: 40, Sample: 2), new(3, MinNote: 61, Sample: 1), new(9, Adsr1: 0x80FF, Adsr2: 0x5FDE, Mode: 4, Sample: 1)],
        SampleA, SampleB);

    [Fact]
    public void A_made_bank_gives_its_programs_tones_and_samples()
    {
        byte[] file = [.. new byte[100], .. MadeBank()];
        int headerSize = 0x820 + 2 * 512 + 512;

        VabBank bank = VabLoader.Read(file, 100, 100 + headerSize, "made");

        Assert.Equal((headerSize, 127), (bank.HeaderSize, bank.Volume));
        Assert.Equal([3, 9], bank.Programs.Select(program => program.Number));
        VabTone tone = bank.Programs[0].Tones[0];
        Assert.Equal((57, 40, 2, 0), (tone.CenterNote, tone.FineTune, tone.Sample, tone.Index));
        Assert.Equal(61, bank.Programs[0].Tones[1].MinNote);
        Assert.Equal((4, 0x80FF, 0x5FDE), (bank.Programs[1].Tones[0].Mode, bank.Programs[1].Tones[0].Adsr1, bank.Programs[1].Tones[0].Adsr2));
        Assert.Equal(2, bank.Samples.Count);
        Assert.Equal(SampleB, bank.SampleOf(tone).ToArray());
        Assert.Equal(SampleA, bank.SampleOf(bank.Programs[1].Tones[0]).ToArray());
    }

    [Fact]
    public void A_truncated_or_incoherent_bank_is_refused_with_its_name()
    {
        byte[] bank = MadeBank();
        int samples = 0x820 + 3 * 512;

        Assert.Contains("X.B, bank 7: sample 2", Refusal(bank[..^1], samples));
        Assert.Contains("X.B, bank 7", Refusal(bank[..0x900], samples));
        Assert.Contains("X.B, bank 7", Refusal(bank[..0x100], samples));
        Assert.Contains("no VAB bank", Refusal(new byte[0x2000], samples));

        byte[] otherVersion = (byte[])bank.Clone();
        otherVersion[4] = 5;
        Assert.Contains("version 6", Refusal(otherVersion, samples));

        byte[] halfBlock = (byte[])bank.Clone();
        halfBlock[samples - 512 + 2] += 1;
        Assert.Contains("X.B, bank 7: sample 1 (0x28 bytes) is not made of whole", Refusal(halfBlock, samples));

        byte[] otherProgram = (byte[])bank.Clone();
        otherProgram[0x820 + 0x14] = 4;
        Assert.Contains("belongs to program 4", Refusal(otherProgram, samples));

        byte[] otherCount = (byte[])bank.Clone();
        otherCount[0x14] = 9;
        Assert.Contains("9 tones", Refusal(otherCount, samples));

        static string Refusal(byte[] file, int samples)
            => Assert.Throws<InvalidDataException>(() => VabLoader.Read(file, 0, samples, "X.B, bank 7")).Message;
    }

    [Fact]
    public void A_tone_without_sample_is_refused_when_it_is_used()
    {
        VabBank bank = VabLoader.Read(VabBuilder.Bank([new(0, Sample: 7)], SampleB), 0, 0x820 + 2 * 512, "made");

        Assert.Contains("made: a tone uses the sample 7", Assert.Throws<InvalidDataException>(() => bank.SampleOf(bank.Programs[0].Tones[0])).Message);
    }

    // The bank and tone counts of docs/BATTLE_SOUND_STUDY.md, section 2. The headers of these files are found by their mark.
    [Theory]
    [InlineData("ABTL.B", 1, 22)]
    [InlineData("ATB.B", 29, 203)]
    [InlineData("CHSE.B", 63, 281)]
    [InlineData("CR.B", 1643, 1643)]
    public void The_banks_of_the_disc_have_the_counts_of_the_study(string name, int banks, int tones)
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("SOUND", name)));
        List<VabBank> read = [];
        for (int at = 0; at < file.Length; at += SectorSize)
        {
            if (file.AsSpan(at).StartsWith("pBAV"u8))
                read.Add(VabLoader.Read(file, at, at + 2 * SectorSize, $"{name}, bank {read.Count + 1}"));
        }

        Assert.Equal((banks, tones), (read.Count, read.Sum(bank => bank.Programs.Sum(program => program.Tones.Count))));
    }

    [Fact]
    public void The_instrument_bank_of_the_music_has_17_programs_and_35_tones()
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("SOUND", "BGM.B")));

        VabBank bank = VabLoader.Read(file, 0xA0 * SectorSize, 0, "BGM.B");

        Assert.Equal((17, 35), (bank.Programs.Count, bank.Programs.Sum(program => program.Tones.Count)));
        Assert.All(bank.Programs.SelectMany(program => program.Tones), tone => Assert.NotEqual(0, bank.SampleOf(tone).Length));
    }
}
