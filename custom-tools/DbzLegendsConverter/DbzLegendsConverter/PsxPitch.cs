namespace DbzLegendsConverter;

/// <summary>The rate the game plays a sample at, from the note and the tuning of its tone (VS.EXE @ 0x800683D8).</summary>
public static class PsxPitch
{
    public const int OutputRate = 44100;

    /// <summary>The pitch register that plays a sample at <see cref="OutputRate"/>.</summary>
    public const int UnityPitch = 0x1000;

    private const int StepsPerSemitone = 16;
    private const int UnityOctave = 5;

    /// <summary>The pitch register of a note.</summary>
    /// <param name="table">One octave of pitches (<see cref="BattleSoundConstants.PitchTable"/>).</param>
    /// <param name="fineTune">In 1/128 semitone, 0 to 127 for the tone; a bend can add up to as much.</param>
    public static int For(IReadOnlyList<ushort> table, int note, int centerNote, int fineTune)
    {
        int step = fineTune / (128 / StepsPerSemitone);
        int semitones = note + 12 * UnityOctave - centerNote + step / StepsPerSemitone;
        int octave = Math.DivRem(semitones, 12, out int semitone) - UnityOctave;
        if (semitones < 0)
            throw new InvalidDataException($"Note {note} is more than {UnityOctave} octaves under the centre note {centerNote}.");

        int pitch = table[semitone * StepsPerSemitone + step % StepsPerSemitone];
        return octave >= 0 ? pitch << octave : pitch >> -octave;
    }

    /// <summary>The rate of a pitch register, in points per second.</summary>
    public static double Rate(int pitch) => pitch * (double)OutputRate / UnityPitch;
}
