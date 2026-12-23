using DbzLegendsConverter;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class ShortSoundTests
{
    private const int SectorSize = 2048;

    // Full loudness at once, and held.
    private const ushort Loud1 = 0x80FF, Loud2 = 0x5FC0;

    // The envelope of two super attack sounds: 1.7 seconds of rise.
    private const ushort Rising1 = 0xB9FF;

    private static readonly BattleSoundConstants Constants = BattleSoundConstants.Read(GameData.File(ConverterInputs.VsExe));

    // The pitches the emulator's saved states hold in the sound registers, for tones of BGM.B and ABTL.B.
    [Theory]
    [InlineData(3, 60, 0x7F1)]
    [InlineData(3, 64, 0xA01)]
    [InlineData(3, 55, 0x5F3)]
    [InlineData(3, 76, 0x1403)]
    [InlineData(8, 45, 0xAD5)]
    public void The_pitch_of_a_note_is_the_one_of_the_game(int program, int note, int expected)
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("SOUND", "BGM.B")));
        VabTone tone = VabLoader.Read(file, 0xA0 * SectorSize, 0, "BGM.B").Programs.Single(p => p.Number == program)
            .Tones.First(t => note >= t.MinNote && note <= t.MaxNote);

        Assert.Equal(expected, PsxPitch.For(Constants.PitchTable, note, tone.CenterNote, tone.FineTune));
    }

    [Theory]
    [InlineData(0, 11025)]
    [InlineData(3, 11671)]
    public void The_first_fighter_bank_is_played_at_the_rates_of_the_study(int index, int rate)
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("SOUND", "ATB.B")));
        VabTone tone = VabLoader.Read(file, 0, 2 * SectorSize, "ATB.B").Programs[0].Tones[index];

        int pitch = PsxPitch.For(Constants.PitchTable, Constants.FighterVoiceFirstNote + 2 * index, tone.CenterNote, tone.FineTune);

        Assert.Equal(rate, (int)Math.Round(PsxPitch.Rate(pitch)));
    }

    [Fact]
    public void A_pitch_goes_up_and_down_by_octaves()
    {
        Assert.Equal(0x1000, PsxPitch.For(Constants.PitchTable, 60, 60, 0));
        Assert.Equal(0x2000, PsxPitch.For(Constants.PitchTable, 72, 60, 0));
        Assert.Equal(0x0400, PsxPitch.For(Constants.PitchTable, 36, 60, 0));
        Assert.Equal(PsxPitch.For(Constants.PitchTable, 61, 60, 0), PsxPitch.For(Constants.PitchTable, 60, 60, 128));
    }

    [Fact]
    public void The_envelopes_settle_where_the_registers_say()
    {
        AdsrEnvelope loud = AdsrEnvelope.For(Loud1, Loud2);
        Assert.InRange(loud.SettleSeconds, 0, 0.001);
        Assert.InRange(loud.FinalLevel, 0x7FF0, 0x7FFF);

        AdsrEnvelope rising = AdsrEnvelope.For(Rising1, Loud2);
        Assert.InRange(rising.SettleSeconds, 1.6, 1.8);
        Assert.InRange(rising.LevelAt(rising.SettleSeconds / 2), 0x4000, 0x7000);

        // Common sound 11 rises, then falls to silence.
        AdsrEnvelope dying = AdsrEnvelope.For(0xADFF, 0x4D80);
        Assert.Equal(0, dying.FinalLevel);
        Assert.Same(dying, AdsrEnvelope.For(0xADFF, 0x4D9E));
    }

    [Fact]
    public void A_sound_played_once_keeps_its_length()
    {
        ShortSound sound = ShortSound.FromTone(VabBuilder.FlatBlock(4, 1), 11025, Loud1, Loud2);

        Assert.Equal((28, 11025, (int?)null), (sound.Samples.Length, sound.SampleRate, sound.LoopStart));
        Assert.InRange(sound.Samples[27], 4 * 4096 - 10, 4 * 4096);
    }

    [Fact]
    public void A_looped_sound_with_a_rise_repeats_a_whole_turn_after_the_rise()
    {
        // One block of lead, then a loop of two blocks.
        byte[] sample = [.. VabBuilder.FlatBlock(4, 0), .. VabBuilder.FlatBlock(4, 4), .. VabBuilder.FlatBlock(-4, 3)];

        ShortSound sound = ShortSound.FromTone(sample, 11025, Rising1, Loud2);

        int start = sound.LoopStart!.Value;
        Assert.Equal(56, sound.Samples.Length - start);
        Assert.Equal(0, (start - 28) % 56);
        Assert.InRange(start / 11025.0, AdsrEnvelope.For(Rising1, Loud2).SettleSeconds, AdsrEnvelope.For(Rising1, Loud2).SettleSeconds + 56 / 11025.0);
        Assert.InRange(sound.Samples[start], 4 * 4096 - 10, 4 * 4096);
        Assert.InRange(sound.Samples[start / 2 / 56 * 56 + 28], 4 * 2048, 4 * 3700);
    }

    [Fact]
    public void A_loop_whose_first_turn_differs_repeats_the_second_one()
    {
        byte[] first = VabBuilder.FlatBlock(1, 4);
        first[0] = 0x10; // filter 1: its first points depend on the previous ones
        byte[] sample = [.. first, .. VabBuilder.FlatBlock(-4, 3)];

        ShortSound sound = ShortSound.FromTone(sample, 11025, Loud1, Loud2);

        Assert.Equal((56, 112), (sound.LoopStart!.Value, sound.Samples.Length));
        Assert.NotEqual(sound.Samples[0], sound.Samples[56]);
    }

    [Fact]
    public void A_looped_sound_that_dies_is_played_once_until_silence()
    {
        byte[] sample = VabBuilder.FlatBlock(4, 7);

        ShortSound sound = ShortSound.FromTone(sample, 11025, 0xADFF, 0x4D80);

        Assert.Null(sound.LoopStart);
        Assert.Equal(0, sound.Samples[^1]);
        Assert.InRange(sound.Seconds, AdsrEnvelope.For(0xADFF, 0x4D80).SettleSeconds, AdsrEnvelope.For(0xADFF, 0x4D80).SettleSeconds + 0.01);
    }

    [Fact]
    public void A_rate_under_8000_Hz_is_doubled_with_the_same_duration_and_loop()
    {
        byte[] sample = [.. VabBuilder.FlatBlock(1, 0), .. VabBuilder.FlatBlock(4, 4), .. VabBuilder.FlatBlock(4, 3)];

        ShortSound sound = ShortSound.FromTone(sample, 3898, Loud1, Loud2);

        Assert.Equal((4 * 3898, 4 * 84, (int?)(4 * 28)), (sound.SampleRate, sound.Samples.Length, sound.LoopStart));
        // Between two equal points, the same value; at the end, the neighbour is the loop start.
        Assert.InRange(sound.Samples[^1], 4 * 4096 - 100, 4 * 4096);
        // Halfway between the lead and the loop.
        Assert.InRange(sound.Samples[4 * 28 - 2], 4096 * 2, 4096 * 3);
    }
}
