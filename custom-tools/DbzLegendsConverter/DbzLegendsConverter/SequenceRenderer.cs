using CasaEngine.Framework.Audio.Psx;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>A sequence as sound: 44100 Hz, left then right.</summary>
/// <param name="LoopStart">Where a looped music goes back to from its end, in frames; null for a music played once.</param>
public sealed record RenderedMusic(short[] Samples, long? LoopStart)
{
    public const int SampleRate = PsxSpu.SampleRate;
    public const int ChannelCount = 2;

    public long FrameCount => Samples.Length / ChannelCount;
}

/// <summary>
/// Plays a sequence of the disc once, ahead of time, with the instruments of its bank and the reverb of the battle. The
/// volumes, bends and voices follow the game's own player (VS.EXE @ 0x8006759C, 0x800696E8); the times follow the tempo
/// in seconds, not the game's screen refreshes. The game itself then only plays an audio file.
/// </summary>
/// <remarks>
/// A looped sequence gives its start, its loop, then its loop again: the file repeats from the second turn, which
/// already holds the notes and the reverb that go on from the turn before.
/// </remarks>
public sealed class SequenceRenderer
{
    private const int ChannelCount = 16;
    private const int VolumeController = 7;
    private const int PanController = 10;
    private const int NoBend = 64;
    private const int ReverbMode = 4;
    private const int MaxVolume = 0x3FFF;

    // The held notes of the disc die within a few seconds after the last event.
    private const int MaxTailSeconds = 30;

    // The longest part of the disc lasts 73 seconds.
    private const int MaxPartSeconds = 600;
    private const int TailBlockFrames = 2048;

    // The whole numbers of the reverb never come back to 0: a few units out of 32768 stay for ever, which nobody hears.
    private const int SilenceLevel = 8;

    private readonly VabBank _bank;
    private readonly BattleSoundConstants _constants;
    private readonly PsxSpu _spu = new(PsxSpuHardwareTables.CreateDefault());
    private readonly ushort[] _sampleAddresses;
    private readonly Channel[] _channels = new Channel[ChannelCount];
    private readonly Voice[] _voices;
    private readonly List<short> _output = [];
    private uint _reverbVoices;
    private long _startedNotes;

    private struct Channel
    {
        public int Program, Volume, Pan;
    }

    private struct Voice
    {
        public bool IsHeld;
        public int Channel, Note, Velocity;
        public VabProgram Program;
        public VabTone? Tone;
        public long Order, StartFrame;
    }

    private SequenceRenderer(VabBank bank, BattleSoundConstants constants)
    {
        _bank = bank;
        _constants = constants;
        _voices = new Voice[constants.MusicVoiceCount];
        for (int i = 0; i < ChannelCount; i++)
            _channels[i] = new Channel { Program = i, Volume = 127, Pan = 64 };

        _sampleAddresses = new ushort[bank.Samples.Count];
        int address = 0;
        for (int i = 0; i < _sampleAddresses.Length; i++)
        {
            _sampleAddresses[i] = (ushort)(address / 8);
            _spu.WriteRam(address, bank.Samples[i].Span);
            address += bank.Samples[i].Length;
        }

        if (address > constants.ReverbWorkAreaStart * 8)
            throw new InvalidDataException($"0x{address:X} bytes of samples go over the reverb area of the sound memory.");

        for (int i = 0; i < constants.ReverbRegisters.Count; i++)
            _spu.SetReverbRegister(i, constants.ReverbRegisters[i]);
        _spu.SetReverbWorkAreaStart(constants.ReverbWorkAreaStart);
        short depth = (short)(constants.ReverbDepth * short.MaxValue / 127);
        _spu.SetReverbOutputVolume(depth, depth);
        _spu.SetReverbEnabled(true);
    }

    /// <param name="name">The sequence, for the error messages.</param>
    /// <exception cref="InvalidDataException">The sequence uses an instrument the bank does not have, never ends, or is
    /// louder than the file allows; the message names it.</exception>
    public static RenderedMusic Render(SeqFile sequence, VabBank bank, BattleSoundConstants constants, string name)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(bank);
        ArgumentNullException.ThrowIfNull(constants);

        try
        {
            return Render(sequence, bank, constants);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"{name}: {exception.Message}", exception);
        }
    }

    private static RenderedMusic Render(SeqFile sequence, VabBank bank, BattleSoundConstants constants)
    {
        var renderer = new SequenceRenderer(bank, constants);
        long? loopStart = null;
        int tempo = sequence.Tempo;
        if (sequence.Loop is { } loop)
        {
            renderer.Play(sequence, 0, loop.FirstEvent, 0, loop.StartTick, ref tempo);
            renderer.Play(sequence, loop.FirstEvent, loop.EventEnd, loop.StartTick, loop.EndTick, ref tempo);
            loopStart = renderer.FrameCount;
            renderer.Play(sequence, loop.FirstEvent, loop.EventEnd, loop.StartTick, loop.EndTick, ref tempo);
        }
        else
        {
            renderer.Play(sequence, 0, sequence.Events.Count, 0, sequence.EndTick, ref tempo);
            renderer.PlayTail();
        }

        short[] samples = [.. renderer._output];
        // The sound unit cuts what is over 16 bits: a point at the limit means a distorted music.
        int loudest = samples.Length == 0 ? 0 : samples.Max(sample => Math.Abs((int)sample));
        if (loudest >= short.MaxValue)
            throw new InvalidDataException($"its {samples.Count(sample => Math.Abs((int)sample) >= short.MaxValue)} loudest points are over the limit of the file.");
        return new RenderedMusic(samples, loopStart);
    }

    /// <summary>The two volume registers of a note, out of 0x3FFF (VS.EXE @ 0x8006759C).</summary>
    public static (ushort Left, ushort Right) VoiceVolume(
        int velocity, int channelVolume, int channelPan, VabBank bank, VabProgram program, VabTone tone, int musicVolume)
    {
        const long Square = 127 * 127;
        long volume = velocity * channelVolume / 127;
        volume = volume * bank.Volume * MaxVolume / Square * program.Volume * tone.Volume / Square;
        long left = volume * musicVolume / 127, right = left;
        foreach (int pan in (ReadOnlySpan<int>)[tone.Pan, program.Pan, channelPan])
        {
            if (pan < 64)
                right = right * pan / 63;
            else
                left = left * (127 - pan) / 63;
        }

        return ((ushort)(left * left / MaxVolume), (ushort)(right * right / MaxVolume));
    }

    /// <summary>The note and the fine tuning, in 1/128 semitone, of a bent note (VS.EXE @ 0x800696E8).</summary>
    public static (int Note, int Fine) Bend(int note, int bend, VabTone tone)
    {
        int amount = bend - NoBend;
        if (amount > 0)
        {
            int up = amount * tone.BendUp;
            return (note + up / 63, up % 63 * 2);
        }

        if (amount == 0)
            return (note, 0);
        int down = amount * tone.BendDown;
        return (note + down / 64 - 1, down % 64 * 2 + 127);
    }

    private long FrameCount => _output.Count / RenderedMusic.ChannelCount;

    // Plays the events of a part whose first tick is now. The part takes a whole number of frames, so that each turn of a
    // loop is the same.
    private void Play(SeqFile sequence, int firstEvent, int eventEnd, long startTick, long endTick, ref int tempo)
    {
        long startFrame = FrameCount;
        double seconds = 0;
        long tick = startTick;
        for (int i = firstEvent; i < eventEnd; i++)
        {
            SeqEvent next = sequence.Events[i];
            AdvanceTo(next.Tick, tempo);
            if (next.Kind == SeqEventKind.Tempo)
                tempo = next.Data1;
            else
                Apply(next);
        }

        AdvanceTo(endTick, tempo);

        void AdvanceTo(long target, int microsecondsPerQuarter)
        {
            seconds += (target - tick) * (microsecondsPerQuarter / 1e6) / sequence.TicksPerQuarter;
            tick = target;
            if (seconds > MaxPartSeconds)
                throw new InvalidDataException($"it lasts more than {MaxPartSeconds} seconds.");
            RenderFrames((int)(startFrame + (long)Math.Round(seconds * RenderedMusic.SampleRate) - FrameCount));
        }
    }

    // After the last event: until the last sound is silent.
    private void PlayTail()
    {
        long limit = FrameCount + MaxTailSeconds * RenderedMusic.SampleRate;
        do
        {
            if (FrameCount > limit)
                throw new InvalidDataException($"it still sounds {MaxTailSeconds} seconds after its end.");
            RenderFrames(TailBlockFrames);
        }
        while (_output.TakeLast(TailBlockFrames * RenderedMusic.ChannelCount).Any(IsHeard));

        int last = _output.FindLastIndex(IsHeard);
        int length = (last / RenderedMusic.ChannelCount + 1) * RenderedMusic.ChannelCount;
        _output.RemoveRange(length, _output.Count - length);
    }

    private static bool IsHeard(short sample) => Math.Abs((int)sample) > SilenceLevel;

    private void RenderFrames(int count)
    {
        if (count <= 0)
            return;
        var block = new short[count * RenderedMusic.ChannelCount];
        _spu.Render(block, count);
        _output.AddRange(block);
    }

    private void Apply(SeqEvent change)
    {
        ref Channel channel = ref _channels[change.Channel];
        switch (change.Kind)
        {
            case SeqEventKind.Program:
                channel.Program = change.Data1;
                break;
            case SeqEventKind.Note when change.Data2 == 0:
                StopNote(change.Channel, channel.Program, change.Data1);
                break;
            case SeqEventKind.Note:
                StartNote(change.Channel, change.Data1, change.Data2);
                break;
            case SeqEventKind.PitchBend:
                for (int i = 0; i < _voices.Length; i++)
                {
                    if (!IsSounding(i, change.Channel))
                        continue;
                    (int note, int fine) = Bend(_voices[i].Note, change.Data1, _voices[i].Tone!);
                    SetPitch(i, note, fine);
                }

                break;
            case SeqEventKind.Control when change.Data1 is VolumeController or PanController:
                if (change.Data1 == VolumeController)
                    channel.Volume = change.Data2;
                else
                    channel.Pan = change.Data2;
                for (int i = 0; i < _voices.Length; i++)
                {
                    if (IsSounding(i, change.Channel))
                        SetVolume(i);
                }

                break;
        }
    }

    // Every tone of the program that answers to the note takes a voice.
    private void StartNote(int channelNumber, int note, int velocity)
    {
        int programNumber = _channels[channelNumber].Program;
        VabProgram program = _bank.Programs.FirstOrDefault(candidate => candidate.Number == programNumber)
            ?? throw new InvalidDataException($"it plays the program {programNumber}, which {_bank.Name} does not have.");
        foreach (VabTone tone in program.Tones)
        {
            if (note < tone.MinNote || note > tone.MaxNote || _bank.SampleOf(tone).IsEmpty)
                continue;

            if (ChooseVoice(tone.Priority) is not { } i)
                continue;
            uint mask = 1u << i;
            _voices[i] = new Voice
            {
                IsHeld = true, Channel = channelNumber, Note = note, Velocity = velocity, Program = program, Tone = tone, Order = _startedNotes++, StartFrame = FrameCount,
            };
            _reverbVoices = (tone.Mode & ReverbMode) != 0 ? _reverbVoices | mask : _reverbVoices & ~mask;
            _spu.SetReverbVoices(_reverbVoices);
            _spu.SetStartAddress(i, _sampleAddresses[tone.Sample - 1]);
            _spu.SetAdsr(i, (uint)(tone.Adsr2 << 16 | tone.Adsr1));
            SetPitch(i, note, 0);
            SetVolume(i);
            _spu.KeyOn(mask);
        }
    }

    private void StopNote(int channel, int program, int note)
    {
        for (int i = 0; i < _voices.Length; i++)
        {
            ref Voice voice = ref _voices[i];
            if (!voice.IsHeld || voice.Channel != channel || voice.Program.Number != program || voice.Note != note)
                continue;
            voice.IsHeld = false;
            _spu.KeyOff(1u << i);
        }
    }

    // A free voice, or the least important one: lowest priority, then quietest, then oldest. A voice more important than
    // the new note is never taken (VS.EXE @ 0x80067320).
    private int? ChooseVoice(int priority)
    {
        int? chosen = null;
        for (int i = 0; i < _voices.Length; i++)
        {
            if (!_voices[i].IsHeld && _spu.GetEnvx(i) == 0)
                return i;
            if (_voices[i].Tone!.Priority <= priority && (chosen is not { } best || Rank(i).CompareTo(Rank(best)) < 0))
                chosen = i;
        }

        return chosen;

        (int, int, long) Rank(int i) => (_voices[i].Tone!.Priority, Level(i), _voices[i].Order);

        // The sound unit still says 0 for a note that starts now; the game counts it as the loudest (0x80067AE8).
        int Level(int i) => _voices[i].StartFrame == FrameCount ? AdsrEnvelope.FullLevel : _spu.GetEnvx(i);
    }

    private bool IsSounding(int i, int channel)
        => _voices[i].Tone is not null && _voices[i].Channel == channel && _voices[i].Program.Number == _channels[channel].Program
           && (_voices[i].IsHeld || _spu.GetEnvx(i) != 0);

    private void SetPitch(int i, int note, int fine)
    {
        VabTone tone = _voices[i].Tone!;
        // The sound unit reads four points per frame at most.
        _spu.SetPitch(i, (ushort)Math.Min(PsxPitch.For(_constants.PitchTable, note, tone.CenterNote, tone.FineTune + fine), 4 * PsxPitch.UnityPitch));
    }

    private void SetVolume(int i)
    {
        ref Voice voice = ref _voices[i];
        ref Channel channel = ref _channels[voice.Channel];
        (ushort left, ushort right) = VoiceVolume(voice.Velocity, channel.Volume, channel.Pan, _bank, voice.Program, voice.Tone!, _constants.MusicVolume);
        _spu.SetVolume(i, right: false, left);
        _spu.SetVolume(i, right: true, right);
    }
}
