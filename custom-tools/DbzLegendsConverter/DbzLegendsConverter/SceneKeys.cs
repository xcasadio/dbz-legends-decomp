namespace DbzLegendsConverter;

/// <param name="Holds">The value stays until the next key instead of moving towards it.</param>
public sealed record SceneKey(int Step, double[] Value, bool Holds);

/// <summary>Turns one value per step into the fewest keys that give the same values within a tolerance.</summary>
public static class SceneKeys
{
    /// <summary>The tolerances of the reduction: a place in units, an angle in 4096ths of a turn (0.25 degree), a colour from 0 to 255.</summary>
    public const double PlaceTolerance = 0.5, AngleTolerance = 0.25 * 4096 / 360, ColorTolerance = 1;

    // A change goes on when the step before or after moves the same way, at this share of its length or more.
    private const double SameMotion = 0.25;

    /// <param name="values">The values of steps that follow each other, the first at <paramref name="firstStep"/>.</param>
    public static IReadOnlyList<SceneKey> Reduce(IReadOnlyList<double[]> values, double tolerance, int firstStep = 0)
    {
        ArgumentNullException.ThrowIfNull(values);
        var keys = new List<SceneKey>();
        int start = 0;
        while (start < values.Count)
        {
            int end = start;
            while (end + 1 < values.Count && !IsJump(values, end, tolerance))
                end++;
            AddMotion(keys, values, start, end, tolerance, firstStep);
            start = end + 1;
        }

        return keys;
    }

    /// <summary>The value of the keys at a step, or between two.</summary>
    public static double[] Evaluate(IReadOnlyList<SceneKey> keys, double step)
    {
        ArgumentNullException.ThrowIfNull(keys);
        int index = 0;
        while (index + 1 < keys.Count && keys[index + 1].Step <= step)
            index++;
        SceneKey key = keys[index];
        if (key.Holds || index + 1 == keys.Count || step <= key.Step)
            return key.Value;
        SceneKey next = keys[index + 1];
        return At(key.Value, next.Value, (step - key.Step) / (next.Step - key.Step));
    }

    /// <summary>Angles without their turns: each one is the closest to the one before.</summary>
    public static IReadOnlyList<double[]> Unwrap(IReadOnlyList<double[]> angles)
    {
        ArgumentNullException.ThrowIfNull(angles);
        var result = new List<double[]>(angles.Count);
        foreach (double[] value in angles)
        {
            double[] previous = result.Count > 0 ? result[^1] : value;
            result.Add(value.Select((angle, axis) => angle - Math.Round((angle - previous[axis]) / 4096) * 4096).ToArray());
        }

        return result;
    }

    /// <summary>
    /// Whether the value is placed again after a step rather than moved: neither the change before nor the one after goes on the
    /// same way. A cut of the camera and a blinking colour are jumps; the start and the end of a move are not.
    /// </summary>
    private static bool IsJump(IReadOnlyList<double[]> values, int step, double tolerance)
    {
        double[] change = Change(step);
        if (change.All(part => Math.Abs(part) <= tolerance))
            return false;
        return !GoesOn(step - 1) && !GoesOn(step + 1);

        double[] Change(int at) => values[at + 1].Zip(values[at], (next, value) => next - value).ToArray();

        bool GoesOn(int at)
        {
            if (at < 0 || at + 1 >= values.Count)
                return false;
            double along = Change(at).Zip(change, (other, part) => other * part).Sum();
            return along >= SameMotion * change.Sum(part => part * part);
        }
    }

    private static void AddMotion(List<SceneKey> keys, IReadOnlyList<double[]> values, int start, int end, double tolerance, int firstStep)
    {
        int at = start;
        while (at < end)
        {
            // The farthest step a straight line reaches with every step between them in the tolerance.
            int next = at + 1;
            for (int candidate = at + 2; candidate <= end; candidate++)
            {
                if (IsStraight(at, candidate))
                    next = candidate;
                else if (candidate - next > 8)
                    break;
            }

            bool holds = next == end && Enumerable.Range(at, end - at + 1).All(step => IsClose(values[step], values[at]));
            keys.Add(new SceneKey(firstStep + at, values[at], holds));
            if (holds)
                return;
            at = next;
        }

        keys.Add(new SceneKey(firstStep + end, values[end], true));

        bool IsStraight(int from, int to)
        {
            for (int step = from + 1; step < to; step++)
            {
                if (!IsClose(At(values[from], values[to], (double)(step - from) / (to - from)), values[step]))
                    return false;
            }

            return true;
        }

        bool IsClose(double[] value, double[] expected) => value.Zip(expected, (a, b) => Math.Abs(a - b) <= tolerance).All(static close => close);
    }

    private static double[] At(double[] from, double[] to, double part) => from.Zip(to, (a, b) => a + (b - a) * part).ToArray();
}
