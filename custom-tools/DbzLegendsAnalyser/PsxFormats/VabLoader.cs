using System.Buffers.Binary;

namespace PsxTools;

/// <summary>One instrument of a VAB bank.</summary>
/// <param name="Number">The number a sequence selects it by, 0 to 127.</param>
/// <param name="Volume">0 to 127.</param>
/// <param name="Pan">0 (left) to 127 (right); 64 is the centre.</param>
/// <param name="Tones">Its tones, in the order of the bank.</param>
public sealed record VabProgram(int Number, int Volume, int Pan, IReadOnlyList<VabTone> Tones);

/// <summary>One tone of a VAB program: a sample, the notes it answers to and how it sounds.</summary>
/// <param name="Index">Its place in the program, from 0.</param>
/// <param name="Priority">The higher ones keep their voice when none is free.</param>
/// <param name="Mode">0 is dry, 4 uses the reverb.</param>
/// <param name="CenterNote">The note that plays the sample at 44100 Hz.</param>
/// <param name="FineTune">Added to the note, in 1/128 semitone.</param>
/// <param name="BendDown">Semitones of a full downward pitch bend.</param>
/// <param name="BendUp">Semitones of a full upward pitch bend.</param>
/// <param name="Adsr1">The envelope register of attack, decay and sustain level.</param>
/// <param name="Adsr2">The envelope register of sustain rate and release.</param>
/// <param name="Sample">The sample number, from 1; 0 means no sample.</param>
public sealed record VabTone(
    int Index, int Priority, int Mode, int Volume, int Pan, int CenterNote, int FineTune, int MinNote, int MaxNote,
    int BendDown, int BendUp, ushort Adsr1, ushort Adsr2, int Sample);

/// <summary>A VAB bank: its instruments, and its ADPCM samples in the file.</summary>
/// <param name="Name">The file and the bank, for the error messages.</param>
/// <param name="Volume">0 to 127.</param>
/// <param name="HeaderSize">Bytes of the header, sample sizes included.</param>
/// <param name="Samples">The bytes of each sample; sample <c>n</c> of a tone is the entry <c>n - 1</c>.</param>
public sealed record VabBank(
    string Name, int Volume, int HeaderSize, IReadOnlyList<VabProgram> Programs, IReadOnlyList<ReadOnlyMemory<byte>> Samples)
{
    /// <summary>The ADPCM sample of a tone.</summary>
    /// <exception cref="InvalidDataException">The bank has no such sample; six spoken lines of CR.B are in this case,
    /// and the game does not read their tone.</exception>
    public ReadOnlyMemory<byte> SampleOf(VabTone tone) => tone.Sample > 0 && tone.Sample <= Samples.Count
        ? Samples[tone.Sample - 1]
        : throw new InvalidDataException($"{Name}: a tone uses the sample {tone.Sample} of {Samples.Count}.");
}

/// <summary>
/// Reads the VAB sound banks of the PSX library, version 6 (docs/BATTLE_SOUND_STUDY.md, section 3). The game keeps the
/// header and the samples at separate places: the caller gives both.
/// </summary>
public static class VabLoader
{
    private const int Version = 6;
    private const int ProgramCount = 128;
    private const int TonesPerProgram = 16;
    private const int MaxSamples = 254;
    private const int ProgramTableOffset = 0x20;
    private const int ProgramSize = 16;
    private const int ToneTableOffset = 0x820;
    private const int ToneSize = 32;
    private const int SizeTableLength = 256 * sizeof(ushort);
    private const int SizeUnit = 8;

    /// <param name="file">The whole file.</param>
    /// <param name="headerOffset">Where the bank's header starts.</param>
    /// <param name="samplesOffset">Where the bank's first sample starts.</param>
    /// <param name="bankName">The file and the bank, for the error messages.</param>
    /// <exception cref="InvalidDataException">The bank is not a VAB, or does not fit the file; the message names it.</exception>
    public static VabBank Read(ReadOnlyMemory<byte> file, int headerOffset, int samplesOffset, string bankName)
    {
        if (headerOffset < 0 || headerOffset > file.Length - ToneTableOffset)
            throw new InvalidDataException($"{bankName}: its header at 0x{headerOffset:X} is outside the file (0x{file.Length:X} bytes).");

        ReadOnlySpan<byte> header = file.Span[headerOffset..];
        if (!header[..4].SequenceEqual("pBAV"u8) || BinaryPrimitives.ReadInt32LittleEndian(header[4..]) != Version)
            throw new InvalidDataException($"{bankName}: no VAB bank of version {Version} at 0x{headerOffset:X}.");

        int programCount = BinaryPrimitives.ReadUInt16LittleEndian(header[0x12..]);
        int toneCount = BinaryPrimitives.ReadUInt16LittleEndian(header[0x14..]);
        int sampleCount = BinaryPrimitives.ReadUInt16LittleEndian(header[0x16..]);
        int sizeTable = ToneTableOffset + programCount * TonesPerProgram * ToneSize;
        int headerSize = sizeTable + SizeTableLength;
        if (programCount > ProgramCount || sampleCount > MaxSamples || headerSize > header.Length)
            throw new InvalidDataException($"{bankName}: {programCount} programs and {sampleCount} samples do not make a bank.");

        // Only the announced sizes count: other values can follow them. The first one is never used.
        var samples = new ReadOnlyMemory<byte>[sampleCount];
        long position = samplesOffset;
        for (int i = 0; i < samples.Length; i++)
        {
            int size = BinaryPrimitives.ReadUInt16LittleEndian(header[(sizeTable + (i + 1) * sizeof(ushort))..]) * SizeUnit;
            if (position < 0 || position + size > file.Length)
                throw new InvalidDataException($"{bankName}: sample {i + 1} (0x{size:X} bytes at 0x{position:X}) is outside the file (0x{file.Length:X} bytes).");
            if (size % AdpcmDecoder.BlockSize != 0)
                throw new InvalidDataException($"{bankName}: sample {i + 1} (0x{size:X} bytes) is not made of whole ADPCM blocks.");
            samples[i] = file.Slice((int)position, size);
            position += size;
        }

        var programs = new List<VabProgram>(programCount);
        for (int number = 0; number < ProgramCount; number++)
        {
            ReadOnlySpan<byte> program = header.Slice(ProgramTableOffset + number * ProgramSize, ProgramSize);
            int count = program[0];
            if (count == 0)
                continue;

            // The tones of the used programs only, in their order.
            if (programs.Count == programCount || count > TonesPerProgram)
                throw new InvalidDataException($"{bankName}: program {number} has {count} tones, and does not fit the {programCount} programs announced.");

            int page = ToneTableOffset + programs.Count * TonesPerProgram * ToneSize;
            var tones = new VabTone[count];
            for (int i = 0; i < count; i++)
                tones[i] = ReadTone(header.Slice(page + i * ToneSize, ToneSize), i, number, bankName);
            programs.Add(new VabProgram(number, program[1], program[4], tones));
        }

        if (programs.Count != programCount || programs.Sum(program => program.Tones.Count) != toneCount)
            throw new InvalidDataException($"{bankName}: it announces {programCount} programs and {toneCount} tones, but has {programs.Count} and {programs.Sum(program => program.Tones.Count)}.");

        return new VabBank(bankName, header[0x18], headerSize, programs, samples);
    }

    private static VabTone ReadTone(ReadOnlySpan<byte> tone, int index, int program, string bankName)
    {
        int owner = BinaryPrimitives.ReadInt16LittleEndian(tone[0x14..]);
        if (owner != program)
            throw new InvalidDataException($"{bankName}: tone {index} of program {program} belongs to program {owner}.");

        return new VabTone(
            index, Priority: tone[0], Mode: tone[1], Volume: tone[2], Pan: tone[3], CenterNote: tone[4], FineTune: tone[5],
            MinNote: tone[6], MaxNote: tone[7], BendDown: tone[12], BendUp: tone[13],
            BinaryPrimitives.ReadUInt16LittleEndian(tone[0x10..]), BinaryPrimitives.ReadUInt16LittleEndian(tone[0x12..]),
            BinaryPrimitives.ReadInt16LittleEndian(tone[0x16..]));
    }
}
