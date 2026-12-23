using DbzLegendsConverter;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class SequenceRendererTests
{
    private const int Rate = RenderedMusic.SampleRate;
    private const int SectorSize = 2048;

    // Full loudness at once, held, and cut at once.
    private const ushort Loud1 = 0x80FF, Loud2 = 0x5FC0;

    private static readonly BattleSoundConstants Constants = BattleSoundConstants.Read(GameData.File(ConverterInputs.VsExe));

    // A square wave of 56 points, for ever: 787.5 Hz at the centre note.
    private static readonly byte[] Square = [.. VabBuilder.FlatBlock(4, 4), .. VabBuilder.FlatBlock(-4, 3)];

    private static VabBank Bank(params VabBuilder.Tone[] tones)
    {
        byte[] file = VabBuilder.Bank(tones, Square);
        return VabLoader.Read(file, 0, file.Length - Square.Length, "made");
    }

    private static readonly VabBuilder.Tone Plain = new(0, Adsr1: Loud1, Adsr2: Loud2);

    // 480 ticks per quarter note at 500000 us: 960 ticks are one second.
    private static RenderedMusic Render(VabBank bank, SeqLoop? loop, long endTick, params SeqEvent[] events)
        => SequenceRenderer.Render(new SeqFile(480, 500000, events, endTick, loop), bank, Constants, "made");

    private static SeqEvent On(long tick, int note, int velocity = 127) => new(tick, SeqEventKind.Note, 0, note, velocity);

    private static SeqEvent Off(long tick, int note) => new(tick, SeqEventKind.Note, 0, note, 0);

    private static short[] Side(RenderedMusic music, int side, double from, double to)
        => Enumerable.Range((int)(from * Rate), (int)((to - from) * Rate)).Select(frame => music.Samples[frame * 2 + side]).ToArray();

    private static double Frequency(short[] points)
        => points.Zip(points.Skip(1)).Count(pair => pair.First < 0 && pair.Second >= 0) * (double)Rate / points.Length;

    private static int Peak(short[] points) => points.Max(point => Math.Abs((int)point));

    [Fact]
    public void A_note_sounds_from_its_start_to_its_end_at_its_pitch()
    {
        RenderedMusic music = Render(Bank(Plain), null, 1920, On(480, 60), Off(960, 60), On(1440, 72), Off(1920, 72));

        Assert.Null(music.LoopStart);
        Assert.Equal(0, Peak(Side(music, 0, 0, 0.499)));
        Assert.Equal(787.5, Frequency(Side(music, 0, 0.5, 0.99)), 5.0);
        Assert.Equal(0, Peak(Side(music, 0, 1.01, 1.49)));
        Assert.Equal(1575, Frequency(Side(music, 0, 1.5, 1.99)), 5.0);
        Assert.Equal(2, (double)music.FrameCount / Rate, 0.01);
    }

    [Fact]
    public void A_tempo_change_moves_what_follows()
    {
        RenderedMusic music = Render(Bank(Plain), null, 960, new SeqEvent(0, SeqEventKind.Tempo, 0, 1000000), On(480, 60), Off(960, 60));

        Assert.Equal(0, Peak(Side(music, 0, 0, 0.999)));
        Assert.Equal(2, (double)music.FrameCount / Rate, 0.01);
    }

    [Fact]
    public void The_position_moves_the_sound_and_the_volume_is_squared()
    {
        VabBank bank = Bank(Plain);
        RenderedMusic left = Render(bank, null, 480, new SeqEvent(0, SeqEventKind.Control, 0, 10, 0), On(0, 60), Off(480, 60));
        Assert.Equal(0, Peak(Side(left, 1, 0, 0.4)));
        int full = Peak(Side(left, 0, 0, 0.4));
        // A wave of 16384 at the volume of the battle music: (82 / 127) squared.
        Assert.Equal(16384 * Math.Pow(82 / 127.0, 2), full, 16384 * 0.01);

        // Half the volume of the channel in the middle of the note: a quarter of the loudness.
        RenderedMusic lower = Render(bank, null, 480, new SeqEvent(0, SeqEventKind.Control, 0, 10, 0), On(0, 60), new SeqEvent(240, SeqEventKind.Control, 0, 7, 64), Off(480, 60));
        Assert.Equal(full, Peak(Side(lower, 0, 0, 0.24)));
        Assert.Equal(full / 4.0, Peak(Side(lower, 0, 0.26, 0.45)), full * 0.01);
    }

    [Fact]
    public void A_bend_moves_the_sounding_note_only()
    {
        RenderedMusic music = Render(Bank(Plain), null, 1920, On(0, 60), new SeqEvent(480, SeqEventKind.PitchBend, 0, 127), Off(960, 60), On(960, 60), Off(1920, 60));

        Assert.Equal(787.5, Frequency(Side(music, 0, 0, 0.49)), 5.0);
        Assert.Equal(787.5 * Math.Pow(2, 2 / 12.0), Frequency(Side(music, 0, 0.5, 0.99)), 5.0);
        Assert.Equal(787.5, Frequency(Side(music, 0, 1.01, 1.9)), 5.0);
    }

    [Theory]
    [InlineData(64, 60, 0)]
    [InlineData(127, 72, 0)]
    [InlineData(96, 66, 12)]
    [InlineData(0, 57, 127)]
    [InlineData(63, 59, 123)]
    public void A_bend_gives_the_note_and_the_tuning_of_the_game(int bend, int note, int fine)
    {
        VabTone tone = Bank(Plain with { BendDown = 2, BendUp = 12 }).Programs[0].Tones[0];

        Assert.Equal((note, fine), SequenceRenderer.Bend(60, bend, tone));
    }

    [Fact]
    public void A_loop_repeats_its_second_turn_which_holds_the_end_of_the_first()
    {
        // The note goes over the end of the loop, which lasts one second and starts at 0.5 second.
        SeqEvent[] events = [On(0, 64), Off(480, 64), On(960, 60), Off(1440, 60), On(1400, 67)];
        SeqEvent[] sorted = [.. events.OrderBy(e => e.Tick)];
        RenderedMusic music = Render(Bank(Plain with { Adsr2 = 0x5FCE }), new SeqLoop(480, 1440, 1, sorted.Length), 1440, sorted);

        Assert.Equal((1.5 * Rate, 2.5 * Rate), (music.LoopStart!.Value, music.FrameCount));
        // The first turn starts with the end of the note 64, the second one with the note 67, still held.
        Assert.NotEqual(Side(music, 0, 0.5, 0.6), Side(music, 0, 1.5, 1.6));
    }

    [Fact]
    public void Too_many_loud_notes_are_refused_instead_of_being_cut()
    {
        VabBank bank = Bank(Plain);
        SeqEvent[] chord = [.. Enumerable.Range(0, 12).Select(_ => On(0, 60)), Off(480, 60)];

        Assert.Contains("over the limit", Assert.Throws<InvalidDataException>(() => Render(bank, null, 480, chord)).Message);
    }

    // The notes started together count as the loudest: they take the voices of the ends of older notes, not their own.
    [Fact]
    public void New_notes_take_the_voices_of_older_ones_not_of_each_other()
    {
        // 12 quiet notes that take seconds to die, then 8 notes at once, for 17 voices.
        VabBank bank = Bank(Plain with { MaxNote = 59, Adsr2 = 0x5FD2, Volume = 20 }, Plain with { MinNote = 60, Volume = 30 });
        SeqEvent[] old = [.. Enumerable.Range(40, 12).Select(note => On(0, note))], oldEnds = [.. Enumerable.Range(40, 12).Select(note => Off(480, note))];
        SeqEvent[] chord = [.. Enumerable.Range(60, 8).Select(note => On(490, note))], chordEnds = [.. Enumerable.Range(60, 8).Select(note => Off(1440, note))];

        short[] sound = Side(Render(bank, null, 1440, [.. old, .. oldEnds, .. chord, .. chordEnds]), 0, 0.6, 1.4);

        foreach (int note in Enumerable.Range(60, 8))
            Assert.InRange(Strength(sound, 787.5 * Math.Pow(2, (note - 60) / 12.0)), 100, 1000);

        static double Strength(short[] points, double frequency)
        {
            double cos = 0, sin = 0;
            for (int i = 0; i < points.Length; i++)
            {
                double angle = 2 * Math.PI * frequency * i / Rate;
                cos += points[i] * Math.Cos(angle);
                sin += points[i] * Math.Sin(angle);
            }

            return 2 * Math.Sqrt(cos * cos + sin * sin) / points.Length;
        }
    }

    [Fact]
    public void A_missing_program_and_an_endless_sound_are_refused()
    {
        VabBank bank = Bank(Plain);

        Assert.Contains("the program 5", Assert.Throws<InvalidDataException>(() => Render(bank, null, 480, new SeqEvent(0, SeqEventKind.Program, 0, 5), On(0, 60))).Message);
        Assert.Contains("still sounds", Assert.Throws<InvalidDataException>(() => Render(bank, null, 480, On(0, 60))).Message);
    }

    // The sound registers of the emulator's saved states hold these volumes, for notes of sequence 8 in battle.
    [Theory]
    [InlineData(3, 60, 0x64D, 0x3F8)]
    [InlineData(8, 45, 0x69A, 0x69A)]
    public void The_volumes_of_the_battle_music_are_those_of_the_game(int program, int note, int left, int right)
    {
        ReadOnlyMemory<byte> file = File.ReadAllBytes(GameData.File(Path.Combine("SOUND", "BGM.B")));
        VabBank bank = VabLoader.Read(file, 0xA0 * SectorSize, 0, "BGM.B");
        SeqFile sequence = SeqLoader.Read(file[(0xB0 * SectorSize)..], "sequence 8");
        VabProgram instrument = bank.Programs.Single(p => p.Number == program);
        VabTone tone = instrument.Tones.First(t => note >= t.MinNote && note <= t.MaxNote);

        HashSet<(ushort, ushort)> played = [];
        int[] programs = Enumerable.Range(0, 16).ToArray(), volumes = Enumerable.Repeat(127, 16).ToArray(), pans = Enumerable.Repeat(64, 16).ToArray();
        foreach (SeqEvent e in sequence.Events)
        {
            if (e.Kind == SeqEventKind.Program)
                programs[e.Channel] = e.Data1;
            else if (e.Kind == SeqEventKind.Control && e.Data1 == 7)
                volumes[e.Channel] = e.Data2;
            else if (e.Kind == SeqEventKind.Control && e.Data1 == 10)
                pans[e.Channel] = e.Data2;
            else if (e.Kind == SeqEventKind.Note && e.Data1 == note && e.Data2 != 0 && programs[e.Channel] == program)
                played.Add(SequenceRenderer.VoiceVolume(e.Data2, volumes[e.Channel], pans[e.Channel], bank, instrument, tone, Constants.MusicVolume));
        }

        Assert.Contains(((ushort)left, (ushort)right), played);
    }
}
