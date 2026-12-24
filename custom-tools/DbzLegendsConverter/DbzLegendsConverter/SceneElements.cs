namespace DbzLegendsConverter;

/// <summary>What the corners or the colours of an element do during a scene.</summary>
public enum SceneChange
{
    /// <summary>Always the same.</summary>
    None,

    /// <summary>One value for the whole element: a scale and an offset for its corners, a factor for its colours.</summary>
    Whole,

    /// <summary>Each corner on its own.</summary>
    Corners,
}

/// <summary>One step of an element.</summary>
public readonly record struct SceneElementStep(int Step, IReadOnlyList<ScenePrimitive> Primitives);

/// <summary>Primitives that a scene always draws together: one mesh of the effect of the scene.</summary>
/// <param name="Instance">Counts the draws of the same primitives in one step.</param>
public sealed record SceneElement(int Entry, int FirstPrimitive, int Count, int Instance, IReadOnlyList<SceneElementStep> Steps)
{
    public bool IsOnScreen => Steps.Any(static step => step.Primitives.Any(static primitive => primitive.Placement is null));

    /// <summary>The number of steps whose corners are not those of a step before.</summary>
    public int ShapeCount => Steps.Select(static step => string.Join(' ', Shape(step).Select(static value => value[0] + "," + value[1] + "," + value[2]))).Distinct().Count();

    public SceneChange ShapeChange => ChangeOf(Steps.Select(Shape).ToArray(), SceneKeys.PlaceTolerance, hasOffset: true);
    public SceneChange ColorChange => ChangeOf(Steps.Select(Colors).ToArray(), SceneKeys.ColorTolerance, hasOffset: false);
    public SceneChange UvChange => ChangeOf(Steps.Select(Uvs).ToArray(), SceneKeys.PlaceTolerance, hasOffset: true);

    /// <summary>The corners in the space of the placement, or on the screen.</summary>
    private static double[][] Shape(SceneElementStep step) => step.Primitives.SelectMany(static primitive =>
        Used(primitive, Corners(primitive.Placement is null ? primitive.Screen : primitive.Vertices))).ToArray();

    /// <summary>A triangle has three corners; the fourth one of its record is not drawn.</summary>
    private static IEnumerable<T> Used<T>(ScenePrimitive primitive, IEnumerable<T> corners) => corners.Take(primitive.Kind == 0 ? 4 : 3);

    private static double[][] Colors(SceneElementStep step) => step.Primitives.SelectMany(static primitive =>
        Used(primitive, [primitive.Color0, primitive.Color1, primitive.Color2, primitive.Color3])).Select(static color =>
        new double[] { color & 0xFF, (color >> 8) & 0xFF, (color >> 16) & 0xFF }).ToArray();

    private static double[][] Uvs(SceneElementStep step) => step.Primitives.SelectMany(static primitive =>
        Used(primitive, [primitive.Uv0, primitive.Uv1, primitive.Uv2, primitive.Uv3])).Select(static uv => new double[] { uv & 0xFF, uv >> 8 }).ToArray();

    private static IEnumerable<double[]> Corners(SceneCorners corners) =>
        new[] { corners.P0, corners.P1, corners.P2, corners.P3 }.Select(static point => new double[] { point.X, point.Y, point.Z });

    /// <summary>Compares each step with the one where the values spread the most, on each axis or channel.</summary>
    private static SceneChange ChangeOf(double[][][] steps, double tolerance, bool hasOffset)
    {
        SceneChange change = SceneChange.None;
        for (int axis = 0; axis < steps[0][0].Length; axis++)
        {
            double[][] values = steps.Select(step => step.Select(value => value[axis]).ToArray()).ToArray();
            double[] widest = values.MaxBy(step => hasOffset ? step.Max() - step.Min() : step.Max())!;
            foreach (double[] step in values)
            {
                if (IsClose(step, values[0], 1, 0))
                    continue;
                change = SceneChange.Whole;
                int low = hasOffset ? Array.IndexOf(widest, widest.Min()) : -1, high = Array.IndexOf(widest, widest.Max());
                double from = low < 0 ? 0 : widest[low], width = widest[high] - from;
                double scale = width == 0 ? 0 : (step[high] - (low < 0 ? 0 : step[low])) / width;
                double offset = low < 0 ? 0 : step[low] - from * scale;
                if (!IsClose(step, widest, scale, offset))
                    return SceneChange.Corners;
            }
        }

        return change;

        bool IsClose(double[] step, double[] reference, double scale, double offset)
        {
            for (int i = 0; i < step.Length; i++)
            {
                if (Math.Abs(reference[i] * scale + offset - step[i]) > tolerance)
                    return false;
            }

            return true;
        }
    }

    /// <summary>A colour over the screen, or the primitive of one while it is not shown.</summary>
    private static bool IsAlone(ScenePrimitive primitive) => primitive.Placement is null
        && (SceneFlash.CoversScreen(primitive) || (primitive.Screen.P0 == primitive.Screen.P1 && primitive.Screen.P0 == primitive.Screen.P2));

    /// <summary>The elements of a scene, in the order it first draws them.</summary>
    public static IReadOnlyList<SceneElement> Of(SceneRecording recording)
    {
        ArgumentNullException.ThrowIfNull(recording);
        var steps = new Dictionary<(int Entry, int First, int Count, int Instance), List<SceneElementStep>>();
        for (int step = 0; step < recording.Steps.Count; step++)
        {
            var instances = new Dictionary<(int, int, int), int>();
            foreach (SceneDraw draw in recording.Steps[step].Draws.Concat(recording.Steps[step].Sprites))
            {
                // A part of a draw that is placed apart is an element of its own, and so is a primitive that hides the whole screen.
                for (int from = 0, to; from < draw.Primitives.Count; from = to)
                {
                    to = from + 1;
                    while (to < draw.Primitives.Count && !IsAlone(draw.Primitives[from]) && !IsAlone(draw.Primitives[to])
                        && draw.Primitives[to].Placement == draw.Primitives[from].Placement
                        && draw.Primitives[to].SemiTransparent == draw.Primitives[from].SemiTransparent)
                        to++;
                    (int, int, int) key = (draw.Entry, draw.FirstPrimitive + from, to - from);
                    int instance = instances[key] = instances.GetValueOrDefault(key, -1) + 1;
                    (int, int, int, int) element = (key.Item1, key.Item2, key.Item3, instance);
                    if (!steps.TryGetValue(element, out List<SceneElementStep>? list))
                        steps[element] = list = [];
                    list.Add(new SceneElementStep(step, draw.Primitives.Skip(from).Take(to - from).ToArray()));
                }
            }
        }

        return steps.Select(static pair => new SceneElement(pair.Key.Entry, pair.Key.First, pair.Key.Count, pair.Key.Instance, pair.Value)).ToArray();
    }
}
