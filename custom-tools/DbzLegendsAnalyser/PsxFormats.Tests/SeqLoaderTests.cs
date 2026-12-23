using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class SeqLoaderTests
{
    private const int SectorSize = 2048;

    // 480 ticks per quarter note, 500000 us (120 per minute), then the two bytes of the time signature.
    private static readonly byte[] Header = [.. "pQES"u8, 0, 0, 0, 1, 1, 0xE0, 0x07, 0xA1, 0x20, 4, 2];

    private static SeqFile Read(params byte[] track) => SeqLoader.Read((byte[])[.. Header, .. track], "made");

    [Fact]
    public void A_made_sequence_gives_its_events_and_its_loop()
    {
        SeqFile sequence = Read(
            0, 0xC2, 5, // program 5 on channel 2
            0, 0xB2, 7, 100, // volume
            0, 99, 16, 0, 98, 15, 0, 6, 0, // without effect, with the running status
            60, 99, 20, 0, 98, 127, // loop start at 60
            0, 0x92, 64, 90, // note on
            0x83, 0x60, 64, 0, // 480 ticks later, note off
            0, 0xE2, 3, 70, // bend: the second byte
            0, 0xFF, 0x51, 0x04, 0x93, 0xE0, // 300000 us
            30, 0xB2, 99, 30, // loop end at 570
            10, 0xFF, 0x2F);

        Assert.Equal((480, 500000, 580L), (sequence.TicksPerQuarter, sequence.Tempo, sequence.EndTick));
        Assert.Equal(
            [
                new SeqEvent(0, SeqEventKind.Program, 2, 5),
                new SeqEvent(0, SeqEventKind.Control, 2, 7, 100),
                new SeqEvent(60, SeqEventKind.Note, 2, 64, 90),
                new SeqEvent(540, SeqEventKind.Note, 2, 64, 0),
                new SeqEvent(540, SeqEventKind.PitchBend, 2, 70),
                new SeqEvent(540, SeqEventKind.Tempo, 0, 300000),
            ],
            sequence.Events);
        Assert.Equal(new SeqLoop(60, 570, 2, 6), sequence.Loop);
    }

    [Fact]
    public void Data_that_is_not_a_sequence_is_refused_with_its_name()
    {
        Assert.Contains("made: at", Refusal(0, 0x92, 64));
        Assert.Contains("unknown event 0x00", Refusal(0, 0x12, 64));
        Assert.Contains("unknown event 0xA0", Refusal(0, 0xA0, 1, 1));
        Assert.Contains("unknown special event 0x01", Refusal(0, 0xFF, 1));
        Assert.Contains("a loop of 3 turns", Refusal(0, 0xB0, 99, 20, 0, 98, 3));
        Assert.Contains("a loop end without its start", Refusal(0, 0xB0, 99, 30));
        Assert.Contains("never ends", Refusal(0, 0xB0, 99, 20, 0, 98, 127, 0, 0xFF, 0x2F));
        Assert.Contains("made: not a SEQ", Assert.Throws<InvalidDataException>(() => SeqLoader.Read(new byte[40], "made")).Message);

        static string Refusal(params byte[] track) => Assert.Throws<InvalidDataException>(() => Read(track)).Message;
    }

    // Beats per minute and loop, or end without loop, in ticks: read by a separate Python reader (docs/BATTLE_SOUND_STUDY.md, section 7).
    public static TheoryData<int, int, int, long, long> DiscSequences => new()
    {
        { 0, 0x53000, 154, 1980, 17339 }, { 1, 0x53974, 205, 4860, 25979 }, { 2, 0x54204, 174, 60, 15419 },
        { 3, 0x54E68, 162, 60, 19259 }, { 4, 0x55B58, 148, 1980, 17339 }, { 5, 0x56018, 150, 60, 19259 },
        { 6, 0x56CAC, 144, 1980, 17339 }, { 7, 0x57478, 300, 2460, 35099 }, { 8, 0x58000, 154, 60, 69179 },
        { 9, 0x5B000, 156, 60, 69179 }, { 10, 0x5D800, 156, 60, 76859 }, { 11, 0x60800, 200, 60, 84539 },
        { 12, 0x63000, 144, 60, 84539 }, { 13, 0x66000, 230, 60, 84539 }, { 14, 0x67800, 196, 60, 65339 },
        { 15, 0x69800, 180, 3900, 69179 }, { 16, 0x6C800, 190, -1, 3456 }, { 17, 0x6D000, 170, -1, 2950 }, { 18, 0x6D800, 200, -1, 5580 },
    };

    [Theory]
    [MemberData(nameof(DiscSequences))]
    public void The_sequences_of_the_disc_have_the_tempo_and_the_loop_of_the_study(int number, int offset, int beatsPerMinute, long loopStart, long end)
    {
        ReadOnlyMemory<byte> file = File.ReadAllBytes(GameData.File(Path.Combine("SOUND", "BGM.B")));

        SeqFile sequence = SeqLoader.Read(file[offset..], $"BGM.B, sequence {number}");

        Assert.Equal(0, offset % (number < 8 ? 4 : SectorSize));
        Assert.Equal(480, sequence.TicksPerQuarter);
        Assert.Equal(beatsPerMinute, (int)Math.Round(60e6 / sequence.Tempo));
        Assert.All(sequence.Events, e => Assert.InRange(e.Tick, 0, sequence.EndTick));
        if (loopStart < 0)
        {
            Assert.Null(sequence.Loop);
            Assert.Equal(end, sequence.EndTick);
        }
        else
        {
            Assert.Equal((loopStart, end), (sequence.Loop!.StartTick, sequence.Loop.EndTick));
            Assert.All(sequence.Events.Take(sequence.Loop.EventEnd).Skip(sequence.Loop.FirstEvent), e => Assert.InRange(e.Tick, loopStart, end));
        }
    }
}
