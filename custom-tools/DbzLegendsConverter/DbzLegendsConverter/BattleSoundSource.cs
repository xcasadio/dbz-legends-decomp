using System.Security.Cryptography;
using CasaEngine.Framework.Audio.Mixing;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>One sound effect or voice of the battle: its asset, and the sample it plays.</summary>
/// <param name="Directory">The folder of the asset, from the project folder.</param>
/// <param name="Sample">The ADPCM sample in the file of the disc.</param>
/// <param name="Rate">Points per second.</param>
/// <param name="Envelope">The registers of the loudness over time, without the release; null plays the sample as it is.</param>
public sealed record BattleSound(
    string Directory, string Name, ReadOnlyMemory<byte> Sample, double Rate, (ushort Adsr1, ushort Adsr2)? Envelope, float Volume, string BusName)
{
    /// <summary>What makes the audio file: two sounds with the same key share it.</summary>
    public string ContentKey => $"{Convert.ToHexString(SHA256.HashData(Sample.Span))}:{Rate:R}:{Envelope}";

    public ShortSound Render() => Envelope is { } envelope
        ? ShortSound.FromTone(Sample.Span, Rate, envelope.Adsr1, envelope.Adsr2)
        : ShortSound.FromSample(Sample.Span, Rate);
}

/// <summary>The sounds of the battle, read from the sound banks of the disc (docs/BATTLE_SOUND_STUDY.md).</summary>
/// <param name="Sounds">The sound effects and the voices.</param>
/// <param name="Music">The music of the battles and of the super attacks, by the game's number, already rendered.</param>
public sealed record BattleSoundSource(IReadOnlyList<BattleSound> Sounds, IReadOnlyList<RenderedMusic> Music)
{
    public const int FighterBankCount = 29;
    public const int SuperAttackBankCount = 63;
    public const int VoiceClipCount = 1643;

    public const string RootDirectory = "Sounds";
    public static readonly string CueDirectory = Path.Combine(RootDirectory, "Cues");
    public static readonly string FighterVoiceDirectory = Path.Combine(RootDirectory, "FighterVoices");
    public static readonly string SuperAttackDirectory = Path.Combine(RootDirectory, "SuperAttacks");
    public static readonly string VoiceClipDirectory = Path.Combine(RootDirectory, "VoiceClips");
    public static readonly string MusicDirectory = Path.Combine(RootDirectory, "Music");

    public static readonly string CueFile = Path.Combine("SOUND", "ABTL.B");
    public static readonly string FighterVoiceFile = Path.Combine("SOUND", "ATB.B");
    public static readonly string SuperAttackFile = Path.Combine("SOUND", "CHSE.B");
    public static readonly string VoiceClipFile = Path.Combine("SOUND", "CR.B");
    public static readonly string MusicFile = Path.Combine("SOUND", "BGM.B");

    /// <summary>The files the converter needs, relative to the input folder.</summary>
    public static readonly IReadOnlyList<string> RequiredFiles = [CueFile, FighterVoiceFile, SuperAttackFile, VoiceClipFile, MusicFile];

    private const int SectorSize = 2048;

    /// <summary>The volume register of a voice at full loudness.</summary>
    private const int MaxVolume = 0x3FFF;

    // The banks of a file, whose samples follow a header of two sectors.
    private const int HeaderSectors = 2;
    private const int FighterBankSectors = 12;
    private const int SuperAttackBankSectors = 62;
    private const int VoiceClipSlotSectors = 34;

    public static string MusicName(int number) => $"sequence-{number:D2}";

    /// <summary>Reads and checks everything, music included: what is written afterwards cannot be refused.</summary>
    /// <exception cref="InvalidDataException">VS.EXE or a sound file is not the expected one; the message names it.</exception>
    public static BattleSoundSource Read(ConverterInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        BattleSoundConstants constants = BattleSoundConstants.Read(inputs.VsExePath);
        List<BattleSound> sounds =
        [
            .. ReadCues(ReadFile(inputs, CueFile), constants),
            .. ReadTones(ReadFile(inputs, FighterVoiceFile), FighterVoiceFile, FighterBankCount, FighterBankSectors, constants, constants.FighterVoiceFirstNote,
                FighterVoiceDirectory, "fighter-bank", LinearVolume(constants.FighterVoiceVolume), AudioBusNames.Voice),
            .. ReadTones(ReadFile(inputs, SuperAttackFile), SuperAttackFile, SuperAttackBankCount, SuperAttackBankSectors, constants, constants.SuperAttackFirstNote,
                // The script of each super attack sets the volume of its sounds.
                SuperAttackDirectory, "scene", 1f, AudioBusNames.Sfx),
            .. ReadVoiceClips(ReadFile(inputs, VoiceClipFile), constants),
        ];

        return new BattleSoundSource(sounds, ReadMusic(ReadFile(inputs, MusicFile), constants));
    }

    private static byte[] ReadFile(ConverterInputs inputs, string name) => File.ReadAllBytes(Path.Combine(inputs.InputDirectory, name));

    private static IEnumerable<BattleSound> ReadCues(byte[] file, BattleSoundConstants constants)
    {
        VabBank bank = VabLoader.Read(file, 0, HeaderSectors * SectorSize, $"{CueFile}, bank 1");
        for (int i = 0; i < constants.Cues.Count; i++)
        {
            BattleCue cue = constants.Cues[i];
            VabTone tone = bank.Programs.FirstOrDefault(program => program.Number == cue.Program)?.Tones.ElementAtOrDefault(cue.Tone)
                ?? throw new InvalidDataException($"{bank.Name}: no tone {cue.Tone} in program {cue.Program}, for the sound {i + 1}.");
            yield return Make(CueDirectory, $"battle-cue-{i + 1:D2}", bank, tone, cue.Note, constants, LinearVolume(constants.CueVolume), AudioBusNames.Sfx);
        }
    }

    // One program per bank, whose tones are played two notes apart.
    private static IEnumerable<BattleSound> ReadTones(
        byte[] file, string fileName, int bankCount, int bankSectors, BattleSoundConstants constants, int firstNote,
        string directory, string prefix, float volume, string busName)
    {
        for (int i = 0; i < bankCount; i++)
        {
            int header = i * bankSectors * SectorSize;
            VabBank bank = VabLoader.Read(file, header, header + HeaderSectors * SectorSize, $"{fileName}, bank {i + 1}");
            if (bank.Programs.Count != 1)
                throw new InvalidDataException($"{bank.Name}: {bank.Programs.Count} programs, expected one.");
            foreach (VabTone tone in bank.Programs[0].Tones)
                yield return Make(directory, $"{prefix}-{i + 1:D2}-tone-{tone.Index + 1}", bank, tone, firstNote + 2 * tone.Index, constants, volume, busName);
        }
    }

    // The samples of the instruments come first in the file, then their header, then the sequences.
    private static RenderedMusic[] ReadMusic(byte[] file, BattleSoundConstants constants)
    {
        int header = constants.MusicBankHeaderSector * SectorSize;
        VabBank bank = VabLoader.Read(file, header, 0, MusicFile);
        int afterHeader = header + (bank.HeaderSize + SectorSize - 1) / SectorSize * SectorSize;
        var sequences = new SeqFile[constants.Sequences.Count];
        for (int i = 0; i < sequences.Length; i++)
        {
            SequencePosition position = constants.Sequences[i];
            int start = position.Offset + (position.FollowsBankHeader ? afterHeader : 0);
            sequences[i] = SeqLoader.Read(file.AsMemory(Math.Min(start, file.Length)), $"{MusicFile}, sequence {i}");
        }

        try
        {
            // Each sequence has its own renderer.
            return Enumerable.Range(0, sequences.Length)
                .AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Min(4, Environment.ProcessorCount))
                .Select(number => SequenceRenderer.Render(sequences[number], bank, constants, $"{MusicFile}, sequence {number}"))
                .ToArray();
        }
        catch (AggregateException exception) when (exception.Flatten().InnerExceptions.OfType<InvalidDataException>().FirstOrDefault() is { } refusal)
        {
            throw new InvalidDataException(refusal.Message, exception);
        }
    }

    /// <summary>How long a spoken line lasts.</summary>
    public static double VoiceClipSeconds(ConverterInputs inputs, BattleSoundConstants constants, int clip)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(constants);
        using FileStream file = File.OpenRead(Path.Combine(inputs.InputDirectory, VoiceClipFile));
        // The file is far larger than a clip: only the start of each slot is read up to it.
        Span<byte> magic = stackalloc byte[4];
        long start = -1;
        int count = -1;
        for (long header = 0; header < file.Length; header += VoiceClipSlotSectors * SectorSize)
        {
            file.Position = header;
            file.ReadExactly(magic);
            if (!magic.SequenceEqual("pBAV"u8))
                continue;
            if (++count > clip)
                return Seconds(header);
            start = header;
        }

        return count == clip ? Seconds(file.Length) : throw new InvalidDataException($"{VoiceClipFile}: there is no clip {clip}.");

        double Seconds(long end)
        {
            var bytes = new byte[end - start];
            file.Position = start;
            file.ReadExactly(bytes);
            VabBank bank = VabLoader.Read(bytes, 0, HeaderSectors * SectorSize, $"{VoiceClipFile}, clip {clip}");
            return ShortSound.FromSample(bank.Samples[0].Span, PsxPitch.Rate(constants.VoiceClipPitch)).Seconds;
        }
    }

    // One sample per clip. Each clip starts on a slot; seven of them take more than one, which the game's own position
    // formula (0x8005DB88) skips. The game ignores the tone: it sets the pitch and the volume itself.
    private static IEnumerable<BattleSound> ReadVoiceClips(byte[] file, BattleSoundConstants constants)
    {
        int count = 0;
        for (int header = 0; header < file.Length; header += VoiceClipSlotSectors * SectorSize)
        {
            if (!file.AsSpan(header).StartsWith("pBAV"u8))
                continue;

            VabBank bank = VabLoader.Read(file, header, header + HeaderSectors * SectorSize, $"{VoiceClipFile}, clip {count}");
            if (bank.Samples.Count != 1 || bank.Samples[0].IsEmpty)
                throw new InvalidDataException($"{bank.Name}: {bank.Samples.Count} samples, expected one.");
            yield return new BattleSound(VoiceClipDirectory, $"voice-clip-{count:D4}", bank.Samples[0], PsxPitch.Rate(constants.VoiceClipPitch), null,
                constants.VoiceClipVolume / (float)MaxVolume, AudioBusNames.Voice);
            count++;
        }

        if (count != VoiceClipCount)
            throw new InvalidDataException($"{VoiceClipFile}: {count} clips, expected {VoiceClipCount}.");
    }

    private static BattleSound Make(
        string directory, string name, VabBank bank, VabTone tone, int note, BattleSoundConstants constants, float volume, string busName)
    {
        ReadOnlyMemory<byte> sample = bank.SampleOf(tone);
        if (sample.IsEmpty)
            throw new InvalidDataException($"{bank.Name}: the sample {tone.Sample} is empty.");
        int pitch;
        try
        {
            pitch = PsxPitch.For(constants.PitchTable, note, tone.CenterNote, tone.FineTune);
            // Refused here if it never settles, not when the sound is written.
            AdsrEnvelope.For(tone.Adsr1, tone.Adsr2);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"{bank.Name}: {exception.Message}", exception);
        }

        return new BattleSound(directory, name, sample, PsxPitch.Rate(pitch), AdsrEnvelope.HeldPart(tone.Adsr1, tone.Adsr2), volume, busName);
    }

    // FUN_8006bdd8: the volume register is the volume, out of 0x7F, times 0x81, out of 0x3FFF.
    private static float LinearVolume(int volume) => volume * 0x81 / (float)MaxVolume;
}
