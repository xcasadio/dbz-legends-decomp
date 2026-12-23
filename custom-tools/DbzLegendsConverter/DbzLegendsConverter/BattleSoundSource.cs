using System.Security.Cryptography;
using CasaEngine.Framework.Audio.Mixing;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>One sound effect or voice of the battle: its asset, and the sample it plays.</summary>
/// <param name="Directory">The folder of the asset, from the project folder.</param>
/// <param name="Sample">The ADPCM sample in the file of the disc.</param>
/// <param name="Rate">Points per second.</param>
/// <param name="Envelope">The registers of the loudness over time, without the release.</param>
public sealed record BattleSound(
    string Directory, string Name, ReadOnlyMemory<byte> Sample, double Rate, (ushort Adsr1, ushort Adsr2) Envelope, float Volume, string BusName)
{
    /// <summary>What makes the audio file: two sounds with the same key share it.</summary>
    public string ContentKey => $"{Convert.ToHexString(SHA256.HashData(Sample.Span))}:{Rate:R}:{Envelope}";

    public ShortSound Render() => ShortSound.FromTone(Sample.Span, Rate, Envelope.Adsr1, Envelope.Adsr2);
}

/// <summary>The sounds of the battle, read from the sound banks of the disc (docs/BATTLE_SOUND_STUDY.md).</summary>
public sealed record BattleSoundSource(IReadOnlyList<BattleSound> Sounds)
{
    public const int FighterBankCount = 29;
    public const int SuperAttackBankCount = 63;

    public const string RootDirectory = "Sounds";
    public static readonly string CueDirectory = Path.Combine(RootDirectory, "Cues");
    public static readonly string FighterVoiceDirectory = Path.Combine(RootDirectory, "FighterVoices");
    public static readonly string SuperAttackDirectory = Path.Combine(RootDirectory, "SuperAttacks");

    public static readonly string CueFile = Path.Combine("SOUND", "ABTL.B");
    public static readonly string FighterVoiceFile = Path.Combine("SOUND", "ATB.B");
    public static readonly string SuperAttackFile = Path.Combine("SOUND", "CHSE.B");

    /// <summary>The files the converter needs, relative to the input folder.</summary>
    public static readonly IReadOnlyList<string> RequiredFiles = [CueFile, FighterVoiceFile, SuperAttackFile];

    private const int SectorSize = 2048;
    // The banks of a file, whose samples follow a header of two sectors.
    private const int HeaderSectors = 2;
    private const int FighterBankSectors = 12;
    private const int SuperAttackBankSectors = 62;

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
        ];

        // Refused here, before anything is written.
        foreach (BattleSound sound in sounds)
            AdsrEnvelope.For(sound.Envelope.Adsr1, sound.Envelope.Adsr2);
        return new BattleSoundSource(sounds);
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

    private static BattleSound Make(
        string directory, string name, VabBank bank, VabTone tone, int note, BattleSoundConstants constants, float volume, string busName)
    {
        int pitch = PsxPitch.For(constants.PitchTable, note, tone.CenterNote, tone.FineTune);
        ReadOnlyMemory<byte> sample = bank.SampleOf(tone);
        if (sample.IsEmpty)
            throw new InvalidDataException($"{bank.Name}: the sample {tone.Sample} is empty.");
        return new BattleSound(directory, name, sample, PsxPitch.Rate(pitch), AdsrEnvelope.HeldPart(tone.Adsr1, tone.Adsr2), volume, busName);
    }

    // FUN_8006bdd8: the volume register is the volume, out of 0x7F, times 0x81, out of 0x3FFF.
    private static float LinearVolume(int volume) => volume * 0x81 / (float)0x3FFF;
}
