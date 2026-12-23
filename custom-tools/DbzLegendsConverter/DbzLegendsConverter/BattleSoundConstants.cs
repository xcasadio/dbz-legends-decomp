using System.Runtime.CompilerServices;

namespace DbzLegendsConverter;

/// <summary>The sample a common battle sound plays, as stored in VS.EXE: indices from 0, and the played note.</summary>
public readonly record struct BattleCue(int Program, int Tone, int Note);

/// <summary>Where a sequence starts in BGM.B.</summary>
/// <param name="FollowsBankHeader">True when <paramref name="Offset"/> counts from the first sector after the header of
/// the instrument bank, false when it counts from the start of the file.</param>
public readonly record struct SequencePosition(int Offset, bool FollowsBankHeader);

/// <summary>
/// The battle sounds' values, read from VS.EXE. The addresses were read in the raw instructions of the file on
/// 2026-12-23 (openspec/changes/add-battle-sound-conversion, design). Volumes and pitches are the game's units.
/// </summary>
public sealed class BattleSoundConstants
{
    public const int CueCount = 22;
    public const int SequenceCount = 19;

    /// <summary>Entries of the pitch table: one octave, 16 steps per semitone.</summary>
    public const int PitchTableSize = 192;

    /// <summary>Registers of the reverb unit, in the order of the hardware.</summary>
    public const int ReverbRegisterCount = 32;

    /// <summary>The sequences given by a memory address; the others are given by a sector of BGM.B.</summary>
    private const int LoadedSequenceCount = 8;

    private const int SectorSize = 2048;

    // Read by the note-to-pitch function @ 0x800683D8.
    private const uint PitchTableAddress = 0x80085700;
    // Read by FUN_8005ef20 @ 0x8005EF20: program, tone, note, 0 for each sound.
    private const uint CueTableAddress = 0x80084C10;
    private const uint SequenceTableAddress = 0x8008481C;
    // The libspu tables of the reverb types: work area starts, then the registers of type 2 (Studio A).
    private const uint ReverbStartTableAddress = 0x800853FC;
    private const uint ReverbTableAddress = 0x80085450;
    private const uint ReverbRecordSize = 0x44;

    public static readonly IReadOnlyList<ExeConstant> Table =
    [
        // Fighter voices and super attack sounds: note = 2 x tone + 36.
        new ExeConstant(nameof(FighterVoiceFirstNote), 0x8005F4E0, 0x2442, "addiu v0,v0,0x24"),
        new ExeConstant(nameof(SuperAttackFirstNote), 0x8005FC3C, 0x2442, "addiu v0,v0,0x24"),
        // The volumes the game gives to a sound, out of 0x7F; the left one, the right one is the same.
        new ExeConstant(nameof(FighterVoiceVolume), 0x8005F50C, 0x3405, "ori a1,zero,0x38"),
        new ExeConstant(nameof(CueVolume), 0x8005EDA0, 0x3404, "ori a0,zero,0x40"),
        // The spoken lines set the voice registers themselves: volume out of 0x3FFF, pitch out of 0x1000 for 44100 Hz.
        new ExeConstant(nameof(VoiceClipVolume), 0x8005D464, 0x3402, "ori v0,zero,0x3fff"),
        new ExeConstant(nameof(VoiceClipPitch), 0x8005D478, 0x3402, "ori v0,zero,0x400"),
        // The music: the sector of the bank header in BGM.B, the volume in battle out of 127, the voices it may use.
        new ExeConstant(nameof(MusicBankHeaderSector), 0x8005E264, 0x2444, "addiu a0,v0,0xa0"),
        new ExeConstant(nameof(MusicVolume), 0x8005EDB4, 0x3402, "ori v0,zero,0x52"),
        new ExeConstant(nameof(MusicVoiceCount), 0x8005D2B8, 0x3404, "ori a0,zero,0x11"),
        new ExeConstant(nameof(ReverbType), 0x8005D4E4, 0x3404, "ori a0,zero,0x2"),
        new ExeConstant(nameof(ReverbDepth), 0x8005D790, 0x3404, "ori a0,zero,0x5"),
    ];

    private readonly IReadOnlyDictionary<string, int> _values;

    private BattleSoundConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
    }

    public int FighterVoiceFirstNote => Value();
    public int SuperAttackFirstNote => Value();
    public int FighterVoiceVolume => Value();
    public int CueVolume => Value();
    public int VoiceClipVolume => Value();
    public int VoiceClipPitch => Value();
    public int MusicBankHeaderSector => Value();
    public int MusicVolume => Value();
    public int MusicVoiceCount => Value();
    public int ReverbType => Value();
    public int ReverbDepth => Value();

    /// <summary>The common sounds, by the game's number minus one.</summary>
    public IReadOnlyList<BattleCue> Cues { get; private init; } = [];

    /// <summary>The pitch of each sixteenth of a semitone of one octave; 0x1000 is the sample's own rate at 44100 Hz.</summary>
    public IReadOnlyList<ushort> PitchTable { get; private init; } = [];

    /// <summary>The start of each sequence, by the game's number.</summary>
    public IReadOnlyList<SequencePosition> Sequences { get; private init; } = [];

    /// <summary>The start of the reverb work area, in units of 8 bytes of sound memory.</summary>
    public ushort ReverbWorkAreaStart { get; private init; }

    /// <summary>The reverb registers of <see cref="ReverbType"/>, in the order of the hardware.</summary>
    public IReadOnlyList<ushort> ReverbRegisters { get; private init; } = [];

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not the expected executable; the message names the constant,
    /// its address, the expected and the found values.</exception>
    public static BattleSoundConstants Read(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        IReadOnlyDictionary<string, int> values = executable.ReadConstants(Table);
        CheckRange(nameof(FighterVoiceVolume), 1, 0x7F);
        CheckRange(nameof(CueVolume), 1, 0x7F);
        CheckRange(nameof(VoiceClipVolume), 1, 0x3FFF);
        CheckRange(nameof(VoiceClipPitch), 1, 0x3FFF);
        CheckRange(nameof(MusicBankHeaderSector), 1, short.MaxValue);
        CheckRange(nameof(MusicVolume), 1, 127);
        CheckRange(nameof(MusicVoiceCount), 1, 24);
        CheckRange(nameof(ReverbType), 1, 9);
        CheckRange(nameof(ReverbDepth), 0, 127);

        ushort[] pitches = ReadHalfwords(executable, nameof(PitchTable), PitchTableAddress, PitchTableSize);
        if (pitches[0] != 0x1000 || pitches.Zip(pitches.Skip(1)).Any(pair => pair.First >= pair.Second) || pitches[^1] >= 0x2000)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(PitchTable)}' at 0x{PitchTableAddress:X8} is not one rising octave from 0x1000.");

        uint type = (uint)values[nameof(ReverbType)];
        return new BattleSoundConstants(values)
        {
            PitchTable = pitches,
            Cues = ReadCues(vsExePath, executable),
            Sequences = ReadSequences(vsExePath, executable),
            ReverbWorkAreaStart = (ushort)executable.ReadWords(nameof(ReverbWorkAreaStart), ReverbStartTableAddress + type * sizeof(uint), 1)[0],
            ReverbRegisters = ReadHalfwords(executable, nameof(ReverbRegisters), ReverbTableAddress + type * ReverbRecordSize, ReverbRegisterCount),
        };

        void CheckRange(string name, int min, int max)
        {
            if (values[name] < min || values[name] > max)
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {values[name]}, expected {min} to {max}.");
        }
    }

    private static BattleCue[] ReadCues(string vsExePath, PsxExecutable executable)
    {
        uint[] words = executable.ReadWords(nameof(Cues), CueTableAddress, CueCount);
        var cues = new BattleCue[CueCount];
        for (int i = 0; i < cues.Length; i++)
        {
            cues[i] = new BattleCue((byte)words[i], (byte)(words[i] >> 8), (byte)(words[i] >> 16));
            if (words[i] >> 24 != 0 || cues[i].Program > 127 || cues[i].Tone > 15 || cues[i].Note > 127)
                throw new InvalidDataException($"'{vsExePath}': '{nameof(Cues)}' at 0x{CueTableAddress + i * sizeof(uint):X8} holds 0x{words[i]:X8}, not a sound.");
        }

        return cues;
    }

    // Eight memory addresses, of sequences loaded together with the bank header, then sectors of BGM.B.
    private static SequencePosition[] ReadSequences(string vsExePath, PsxExecutable executable)
    {
        uint[] words = executable.ReadWords(nameof(Sequences), SequenceTableAddress, SequenceCount);
        var positions = new SequencePosition[SequenceCount];
        for (int i = 0; i < positions.Length; i++)
        {
            bool isLoaded = i < LoadedSequenceCount;
            long offset = isLoaded ? (long)words[i] - words[0] : (long)words[i] * SectorSize;
            if (offset < 0 || offset > int.MaxValue || (i != 0 && i != LoadedSequenceCount && offset <= positions[i - 1].Offset))
                throw new InvalidDataException($"'{vsExePath}': '{nameof(Sequences)}' at 0x{SequenceTableAddress + i * sizeof(uint):X8} holds 0x{words[i]:X8}, out of order.");
            positions[i] = new SequencePosition((int)offset, isLoaded);
        }

        return positions;
    }

    private static ushort[] ReadHalfwords(PsxExecutable executable, string name, uint address, int count)
    {
        uint[] words = executable.ReadWords(name, address, count / 2);
        return words.SelectMany(word => new[] { (ushort)word, (ushort)(word >> 16) }).ToArray();
    }

    private int Value([CallerMemberName] string name = "") => _values[name];
}
