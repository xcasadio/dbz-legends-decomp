using System.Collections.Concurrent;
using CasaEngine.Framework.Audio.Psx;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The loudness of a held note over time, from the ADSR registers of its tone: attack, decay and sustain. The release is
/// left to the battle, which fades the sounds it stops. The levels are those of the engine's <see cref="PsxSpu"/>.
/// </summary>
public sealed class AdsrEnvelope
{
    /// <summary>The level of full loudness.</summary>
    public const int FullLevel = 0x7FFF;

    // A held note of the game that still changes after this time would make a huge file: refused.
    private const int MaxSeconds = 60;

    private static readonly ConcurrentDictionary<(ushort, ushort), AdsrEnvelope> Known = new();

    private readonly short[] _levels;

    private AdsrEnvelope(short[] levels)
    {
        _levels = levels;
    }

    /// <summary>When the level stops changing, in seconds from the start.</summary>
    public double SettleSeconds => (double)(_levels.Length - 1) / PsxSpu.SampleRate;

    /// <summary>The level that stays as long as the note is held; 0 when the sound dies by itself.</summary>
    public int FinalLevel => _levels[^1];

    /// <summary>The level at a time from the start of the note, 0 to <see cref="FullLevel"/>.</summary>
    public int LevelAt(double seconds) => _levels[(int)Math.Min(seconds * PsxSpu.SampleRate, _levels.Length - 1)];

    /// <summary>The two registers without the release, which does not change the held sound.</summary>
    public static (ushort Adsr1, ushort Adsr2) HeldPart(ushort adsr1, ushort adsr2) => (adsr1, (ushort)(adsr2 & 0xFFC0));

    /// <exception cref="InvalidDataException">The level still changes after a minute.</exception>
    public static AdsrEnvelope For(ushort adsr1, ushort adsr2) => Known.GetOrAdd(HeldPart(adsr1, adsr2), key => Compute(key.Item1, key.Item2));

    private static AdsrEnvelope Compute(ushort adsr1, ushort adsr2)
    {
        // One silent block, repeated for ever: only the envelope of the voice is read.
        var spu = new PsxSpu(PsxSpuHardwareTables.CreateDefault());
        var block = new byte[AdpcmDecoder.BlockSize];
        block[1] = 7;
        spu.WriteRam(0, block);
        spu.SetAdsr(0, (uint)(adsr2 << 16 | adsr1));
        spu.KeyOn(1);

        // The decay always takes one step, and leaves to the sustain under this level.
        int sustainLevel = ((adsr1 & 0xF) + 1) * 0x800;
        bool isRising = (adsr2 & 0x4000) == 0;
        bool isConstant = (adsr2 >> 6 & 0x7F) == 0x7F;
        var levels = new List<short>();
        Span<short> frame = stackalloc short[2];
        bool attackDone = false;
        bool sustained = false;
        while (levels.Count < MaxSeconds * PsxSpu.SampleRate)
        {
            int level = spu.GetEnvx(0);
            levels.Add((short)level);
            sustained |= attackDone && level < FullLevel && level < sustainLevel;
            attackDone |= level >= FullLevel;
            if (sustained && (isConstant || (isRising ? level >= FullLevel : level == 0)))
                return new AdsrEnvelope([.. levels]);
            spu.Render(frame, 1);
        }

        throw new InvalidDataException($"The envelope 0x{adsr1:X4} 0x{adsr2:X4} still changes after {MaxSeconds} seconds.");
    }
}
