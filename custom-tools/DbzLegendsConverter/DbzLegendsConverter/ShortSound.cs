using PsxTools;

namespace DbzLegendsConverter;

/// <summary>A sound effect or a voice, ready to be written: mono, 16 bits.</summary>
/// <param name="LoopStart">Where a looped sound goes back to from its end, in points; null for a sound played once.</param>
public sealed record ShortSound(short[] Samples, int SampleRate, int? LoopStart)
{
    /// <summary>The lowest rate the engine's audio backend takes (MonoGame, 8000 to 48000 Hz).</summary>
    public const int MinSampleRate = 8000;

    public double Seconds => (double)Samples.Length / SampleRate;

    /// <summary>The sample as it is, at a rate.</summary>
    public static ShortSound FromSample(ReadOnlySpan<byte> sample, double rate)
        => AtLeastMinRate(AdpcmDecoder.Decode(sample).Samples, rate, null);

    /// <summary>
    /// The sample as the game plays it while the note is held: at its rate, with its envelope. A looped sample gives its
    /// lead, the turns the envelope needs to settle, then one last turn, the only one to repeat. A looped sample whose
    /// envelope dies becomes a sound played once.
    /// </summary>
    public static ShortSound FromTone(ReadOnlySpan<byte> sample, double rate, ushort adsr1, ushort adsr2)
    {
        AdsrEnvelope envelope = AdsrEnvelope.For(adsr1, adsr2);
        AdpcmSound decoded = AdpcmDecoder.Decode(sample);
        if (decoded.LoopStart is not { } start)
            return AtLeastMinRate(Shape(decoded.Samples), rate, null);

        int turn = decoded.Samples.Length - start;
        int settled = (int)Math.Ceiling(envelope.SettleSeconds * rate);
        int turnsBefore = Math.Max(0, (settled - start + turn - 1) / turn);
        if (envelope.FinalLevel == 0)
        {
            short[] dying = AdpcmDecoder.Decode(sample, Math.Max(1, turnsBefore)).Samples;
            return AtLeastMinRate(Shape(dying), rate, null);
        }

        // The last turn must be the one that repeats: the first one can differ, the filter starts it from the lead.
        short[] played = AdpcmDecoder.Decode(sample, turnsBefore + 2).Samples;
        int loopStart = start + turnsBefore * turn;
        if (!played.AsSpan(loopStart, turn).SequenceEqual(played.AsSpan(loopStart + turn, turn)))
            loopStart += turn;

        return AtLeastMinRate(Shape(played[..(loopStart + turn)]), rate, loopStart);

        short[] Shape(short[] points)
        {
            for (int i = 0; i < points.Length; i++)
                points[i] = (short)(points[i] * envelope.LevelAt(i / rate) / AdsrEnvelope.FullLevel);
            return points;
        }
    }

    // Doubles the number of points until the rate is accepted: same pitch, same duration.
    private static ShortSound AtLeastMinRate(short[] points, double rate, int? loopStart)
    {
        while (rate < MinSampleRate)
        {
            points = Double(points, loopStart);
            rate *= 2;
            loopStart *= 2;
        }

        return new ShortSound(points, (int)Math.Round(rate), loopStart);
    }

    // Each new point is the middle of its two neighbours, on the cubic curve through four points (Catmull-Rom).
    private static short[] Double(short[] points, int? loopStart)
    {
        var doubled = new short[points.Length * 2];
        for (int i = 0; i < points.Length; i++)
        {
            doubled[i * 2] = points[i];
            int middle = 9 * (points[i] + At(i + 1)) - At(i - 1) - At(i + 2);
            doubled[i * 2 + 1] = (short)Math.Clamp((int)Math.Round(middle / 16.0), short.MinValue, short.MaxValue);
        }

        return doubled;

        int At(int i)
        {
            if (i >= points.Length)
                i = loopStart is { } start ? start + (i - points.Length) % (points.Length - start) : -1;
            return i < 0 ? 0 : points[i];
        }
    }
}
