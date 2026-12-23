using System.Buffers.Binary;

namespace PsxTools;

public enum SeqEventKind
{
    /// <summary>Note, then its velocity; velocity 0 ends the note.</summary>
    Note,

    /// <summary>The program (instrument) of the channel.</summary>
    Program,

    /// <summary>Controller number, then its value: 7 is the volume, 10 the position.</summary>
    Control,

    /// <summary>Pitch bend, 0 to 127; 64 is none.</summary>
    PitchBend,

    /// <summary>Microseconds per quarter note, for the whole sequence.</summary>
    Tempo,
}

/// <summary>One event of a sequence, at its time in ticks from the start.</summary>
public readonly record struct SeqEvent(long Tick, SeqEventKind Kind, int Channel, int Data1, int Data2 = 0);

/// <summary>The endless loop of a sequence: from <paramref name="EndTick"/> it goes back to <paramref name="StartTick"/>.</summary>
/// <param name="FirstEvent">The index of the first event after the loop start.</param>
/// <param name="EventEnd">The index after the last event of the loop.</param>
public sealed record SeqLoop(long StartTick, long EndTick, int FirstEvent, int EventEnd);

/// <summary>A sequence: its notes and controls, and the tempo it starts with.</summary>
/// <param name="Tempo">Microseconds per quarter note.</param>
public sealed record SeqFile(int TicksPerQuarter, int Tempo, IReadOnlyList<SeqEvent> Events, long EndTick, SeqLoop? Loop);

/// <summary>
/// Reads the SEQ sequences of the PSX library, version 1: one MIDI-like track (docs/BATTLE_SOUND_STUDY.md, section 3).
/// The loop is written with the controls 99 = 20 and 99 = 30, whose control 98 gives the count; the other values of 98
/// and 99, and their data 6, do nothing in the game (VS.EXE @ 0x8007010C) and are left out.
/// </summary>
public static class SeqLoader
{
    private const int HeaderSize = 15;
    private const int LoopStartValue = 20;
    private const int LoopEndValue = 30;
    private const int EndlessLoopCount = 127;

    /// <param name="file">The bytes from the start of the sequence; it can go on after its end.</param>
    /// <param name="name">The sequence, for the error messages.</param>
    /// <exception cref="InvalidDataException">The data is not such a sequence; the message names it.</exception>
    public static SeqFile Read(ReadOnlyMemory<byte> file, string name)
    {
        ReadOnlySpan<byte> data = file.Span;
        if (data.Length < HeaderSize || !data[..4].SequenceEqual("pQES"u8) || BinaryPrimitives.ReadUInt32BigEndian(data[4..]) != 1)
            throw new InvalidDataException($"{name}: not a SEQ sequence of version 1.");

        int ticksPerQuarter = BinaryPrimitives.ReadUInt16BigEndian(data[8..]);
        int startTempo = ReadTempo(data[10..]);
        if (ticksPerQuarter == 0 || startTempo == 0)
            throw new InvalidDataException($"{name}: {ticksPerQuarter} ticks per quarter note and a tempo of {startTempo} make no time.");

        var reader = new Reader(file, HeaderSize, name);
        var events = new List<SeqEvent>();
        long tick = 0;
        int status = 0;
        (long Tick, int Event)? loopStart = null;
        SeqLoop? loop = null;
        bool waitsForLoopCount = false;
        while (true)
        {
            tick += reader.Variable();
            // Without a status byte, the event has the status of the previous one.
            if (reader.Peek() >= 0x80)
                status = reader.Byte();
            int channel = status & 0xF;
            switch (status >> 4)
            {
                case 0x9:
                    events.Add(new SeqEvent(tick, SeqEventKind.Note, channel, reader.Data(), reader.Data()));
                    break;
                case 0xB:
                    ReadControl(reader.Data(), reader.Data());
                    break;
                case 0xC:
                    events.Add(new SeqEvent(tick, SeqEventKind.Program, channel, reader.Data()));
                    break;
                case 0xE:
                    // The game only uses the second byte, the coarse one.
                    reader.Data();
                    events.Add(new SeqEvent(tick, SeqEventKind.PitchBend, channel, reader.Data()));
                    break;
                case 0xF when status == 0xFF:
                    // Unlike MIDI, no length follows the kind.
                    int kind = reader.Byte();
                    if (kind == 0x2F)
                        return loopStart is null || loop is not null
                            ? new SeqFile(ticksPerQuarter, startTempo, events, tick, loop)
                            : throw new InvalidDataException($"{name}: a loop starts at tick {loopStart.Value.Tick} and never ends.");
                    if (kind != 0x51)
                        throw reader.Error($"unknown special event 0x{kind:X2}");
                    int tempo = reader.Byte() << 16 | reader.Byte() << 8 | reader.Byte();
                    if (tempo == 0)
                        throw reader.Error("a tempo of 0");
                    events.Add(new SeqEvent(tick, SeqEventKind.Tempo, 0, tempo));
                    break;
                default:
                    throw reader.Error($"unknown event 0x{status:X2}");
            }

            void ReadControl(int control, int value)
            {
                if (control == 99 && value == LoopStartValue)
                {
                    if (loopStart is not null)
                        throw reader.Error("a second loop");
                    loopStart = (tick, events.Count);
                    waitsForLoopCount = true;
                }
                else if (control == 99 && value == LoopEndValue)
                {
                    if (loopStart is not { } start || loop is not null || waitsForLoopCount || tick <= start.Tick)
                        throw reader.Error("a loop end without its start");
                    loop = new SeqLoop(start.Tick, tick, start.Event, events.Count);
                }
                else if (control == 98 && waitsForLoopCount)
                {
                    if (value != EndlessLoopCount)
                        throw reader.Error($"a loop of {value} turns, not an endless one");
                    waitsForLoopCount = false;
                }
                else if (control is not (6 or 98 or 99))
                {
                    events.Add(new SeqEvent(tick, SeqEventKind.Control, channel, control, value));
                }
            }
        }
    }

    private static int ReadTempo(ReadOnlySpan<byte> bytes) => bytes[0] << 16 | bytes[1] << 8 | bytes[2];

    private sealed class Reader(ReadOnlyMemory<byte> data, int position, string name)
    {
        public int Peek() => position < data.Length ? data.Span[position] : throw Error("it goes past the end of the data");

        public int Byte()
        {
            int value = Peek();
            position++;
            return value;
        }

        /// <summary>A value of an event, on 7 bits.</summary>
        public int Data() => Peek() < 0x80 ? Byte() : throw Error($"a value of 0x{Peek():X2}");

        /// <summary>A length of time: 7 bits per byte, the last byte has its high bit clear.</summary>
        public long Variable()
        {
            long value = 0;
            for (int i = 0; i < 4; i++)
            {
                int next = Byte();
                value = value << 7 | (long)(next & 0x7F);
                if (next < 0x80)
                    return value;
            }

            throw Error("a time on more than four bytes");
        }

        public InvalidDataException Error(string reason) => new($"{name}: at 0x{position:X}, {reason}.");
    }
}
