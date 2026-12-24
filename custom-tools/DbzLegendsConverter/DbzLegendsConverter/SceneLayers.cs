using PsxTools;

namespace DbzLegendsConverter;

public enum SceneBlend
{
    Alpha,
    Additive,
    Subtractive,
}

/// <param name="U">From 0 to 1 over all the cells; the mesh shows the first one.</param>
/// <param name="Color">What multiplies the picture, 255 for its own colours.</param>
public readonly record struct SceneCorner(ScenePlace Place, double U, double V, byte Red, byte Green, byte Blue);

/// <summary>A polygon of a mesh: the corners of a quadrilateral go in Z, as those of the game.</summary>
public sealed record SceneFace(IReadOnlyList<SceneCorner> Corners);

/// <summary>
/// One mesh of the effect of a scene, with what it does during the scene. The keys are dated in steps from the start of the
/// scene; places are relative to the middle of the scene.
/// </summary>
/// <param name="Picture">The cells of the picture, side by side.</param>
/// <param name="FirstStep">The step that shows it first.</param>
/// <param name="EndStep">The step that no longer shows it.</param>
/// <param name="Angles">In 4096ths of a turn around x, y and z, turned in the order z, x, y.</param>
/// <param name="Color">Multiplies the picture, 128 for its own colours.</param>
/// <param name="Cell">The cell of the picture, by its number.</param>
/// <param name="Visible">1 when it is shown.</param>
public sealed record SceneLayer(
    string Name, SceneBlend Blend, PsxImageDecoder.RgbaImage Picture, int CellCount, IReadOnlyList<SceneFace> Faces, int FirstStep, int EndStep,
    IReadOnlyList<SceneKey> Position, IReadOnlyList<SceneKey> Angles, IReadOnlyList<SceneKey> Scale, IReadOnlyList<SceneKey> Color,
    IReadOnlyList<SceneKey> Cell, IReadOnlyList<SceneKey> Visible);

/// <summary>What a scene draws, apart from its fighters.</summary>
public sealed record SceneShapes(IReadOnlyList<SceneLayer> Layers, IReadOnlyList<SceneFlash> Flashes);

/// <summary>
/// Makes the meshes of a scene from what the game draws at each step. An element whose corners or colours change on their own
/// has a mesh for each of its poses, shown in turn as the game does.
/// </summary>
public static class SceneLayers
{
    // The pictures of a mesh are side by side in one texture.
    private const int MaximumCells = 32;

    private const int MaximumTextureSize = 4096;

    private const int OwnColor = 128;

    /// <param name="memory">What the battle has loaded before the scene.</param>
    /// <exception cref="NotSupportedException">An element cannot be made; the message names it.</exception>
    public static SceneShapes Build(SceneRecording recording, SceneVideoMemory memory, SceneSpace space, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(recording);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(space);
        IReadOnlyList<SceneElement> elements = SceneElement.Of(recording);
        var frames = elements.Select(static _ => new List<Frame>()).ToArray();
        var reader = new PictureReader(memory);
        ILookup<int, (int Element, SceneElementStep Step)> steps = elements
            .SelectMany((element, index) => element.Steps.Select(step => (index, step))).ToLookup(static pair => pair.step.Step);
        for (int step = 0; step < recording.Steps.Count; step++)
        {
            memory.Apply(recording.Steps[step]);
            foreach ((int element, SceneElementStep shown) in steps[step])
            {
                ScenePrimitive[] primitives = shown.Primitives.Select(primitive => Moved(primitive, recording.Steps[step].Camera, space, constants)).ToArray();
                // A primitive without a surface shows nothing.
                if (primitives.All(IsFlat))
                    continue;
                frames[element].Add(new Frame(step, primitives, primitives.Select(reader.Read).ToArray()));
            }
        }

        // Two elements of an entry can start with the same primitive and not have as many.
        HashSet<SceneElement> longer = [.. elements.GroupBy(static element => (element.Entry, element.FirstPrimitive, element.Instance)).SelectMany(static group => group.Skip(1))];
        (SceneElement element, List<Frame> Frames)[] drawn = elements.Select((element, index) => (element, Frames: frames[index])).Where(static pair => pair.Frames.Count > 0).ToArray();
        return new SceneShapes(drawn.SelectMany(pair => ByBlend(pair.Frames.Where(static frame => !IsFlash(frame)).ToList()).SelectMany(ByPose).SelectMany((frames, part) => Build(recording, NameOf(pair.element, part), frames, space, constants))).ToArray(),
            drawn.SelectMany(static pair =>
                SceneFlash.Of(pair.Frames.Where(IsFlash).Select(static frame => (frame.Step, frame.Primitives[0], frame.Pictures[0].Content)).ToArray())).ToArray());

        string NameOf(SceneElement element, int part) => $"{EntryName(element.Entry)}-{element.FirstPrimitive}" + (longer.Contains(element) ? $"-of-{element.Count}" : "")
            + (element.Instance > 0 ? $"-{element.Instance}" : "") + (part > 0 ? $"-part-{part}" : "");
    }

    private static string EntryName(int entry) => entry < SceneSprites.FirstEntry ? $"{entry}" : $"effect-{entry - SceneSprites.FirstEntry}";

    private static bool IsFlash(Frame frame)
        => frame.Primitives.Length == 1 && SceneFlash.Covers(frame.Primitives[0], frame.Pictures[0].Content);

    /// <summary>
    /// The corners of a primitive once the scene has moved them on the screen: from the middle of the screen when it writes some of
    /// them there, or around the place of the primitive.
    /// </summary>
    private static ScenePrimitive Moved(ScenePrimitive primitive, SceneCamera camera, SceneSpace space, VsExeConstants constants)
    {
        SceneCorners screen = primitive.Screen, corners = primitive.Vertices;
        if (primitive.Placement is null)
            return primitive with { Vertices = Each(corner => FromMiddle(At(screen, corner))) };
        if (screen == default)
            return primitive;

        (ScenePlace origin, SceneTurn turn, ScenePlace scale) = InWorld(primitive.Placement, camera, space);
        SceneTurn toCamera = SceneSpace.Orientation(camera).Inverse();
        double drop = SceneSpace.PictureDrop(camera, constants);
        if (primitive.FixedCorners != 0)
            return primitive with { Placement = null, Vertices = Each(corner => (primitive.FixedCorners >> corner & 1) != 0 ? FromMiddle(At(screen, corner)) : Projected(corner)) };

        // A pixel is as large as the distance makes it, then the mesh is turned and scaled.
        double pixel = -Seen(default).Z / constants.ProjectionDistance;
        return primitive with
        {
            Vertices = Each(corner =>
            {
                ScenePlace move = turn.Inverse().Turn(SceneSpace.Orientation(camera).Turn(new ScenePlace(At(screen, corner).X * pixel, -At(screen, corner).Y * pixel, 0)));
                ScenePoint from = At(corners, corner);
                return new ScenePoint((int)Math.Round(from.X + move.X / scale.X), (int)Math.Round(from.Y - move.Y / scale.Y), (int)Math.Round(from.Z - move.Z / scale.Z));
            }),
        };

        // Where the camera sees a corner: to its right, above its axis, and less than 0 in front of it.
        ScenePlace Seen(ScenePoint corner) => toCamera.Turn(origin + turn.Turn(new ScenePlace(corner.X * scale.X, -corner.Y * scale.Y, -corner.Z * scale.Z)) - space.Eye(camera));

        ScenePoint Projected(int corner)
        {
            ScenePlace seen = Seen(At(corners, corner));
            double perUnit = constants.ProjectionDistance / -seen.Z;
            return new ScenePoint((int)Math.Round(seen.X * perUnit) + At(screen, corner).X, (int)Math.Round(drop - seen.Y * perUnit) + At(screen, corner).Y, 0);
        }

        static SceneCorners Each(Func<int, ScenePoint> corner) => new(corner(0), corner(1), corner(2), corner(3));
        static ScenePoint At(SceneCorners corners, int corner) => corner switch { 0 => corners.P0, 1 => corners.P1, 2 => corners.P2, _ => corners.P3 };
        static ScenePoint FromMiddle(ScenePoint point) => new(point.X - SceneFlash.Width / 2, point.Y - SceneFlash.Height / 2, 0);
    }

    /// <summary>A mesh has one blend mode: the primitives of each mode are a mesh of their own.</summary>
    private static IEnumerable<List<Frame>> ByBlend(List<Frame> frames) => frames
        .SelectMany(static frame => Enumerable.Range(0, frame.Primitives.Length).GroupBy(index => (frame.Primitives[index].TexturePage >> 5, frame.Primitives[index].SemiTransparent, frame.Primitives[index].RawTexture))
            .Select(group => (Key: $"{group.Key}:{string.Join(',', group)}",
                Frame: new Frame(frame.Step, group.Select(index => frame.Primitives[index]).ToArray(), group.Select(index => frame.Pictures[index]).ToArray()))))
        .GroupBy(static part => part.Key, static part => part.Frame).Select(static group => group.ToList());

    /// <summary>
    /// The meshes of an element that changes its shape or the pattern of its colours: one for each, shown at its own steps. The
    /// steps of a mesh differ by a scale, a move and a tint only, and it has no more pictures than a texture can hold.
    /// </summary>
    private static IEnumerable<List<Frame>> ByPose(List<Frame> frames)
    {
        IEnumerable<List<Frame>> shapes = AreRectangles(frames) ? [frames] : Split(frames, ShapeOf, static (reference, shape) => FitShape(reference, shape) is not null);
        return shapes.SelectMany(static part => Split(part, ColorsOf, static (reference, colors) => FitColor(reference, colors) is not null)).SelectMany(ByPictures)
            .OrderBy(static part => part[0].Step);

        // The largest ones first: the others are made from them, and lose nothing.
        static IEnumerable<List<Frame>> Split(List<Frame> frames, Func<Frame, double[][]> read, Func<double[][], double[][], bool> fits)
        {
            var groups = new List<(double[][] Reference, List<Frame> Frames)>();
            foreach ((Frame frame, double[][] values) in frames.Select(frame => (frame, read(frame)))
                .OrderByDescending(static pair => Enumerable.Range(0, 3).Sum(axis => pair.Item2.Max(value => value[axis]) - pair.Item2.Min(value => Math.Min(value[axis], 0)))))
            {
                int kinds = frame.Primitives.Length;
                (double[][] Reference, List<Frame> Frames) group = groups.FirstOrDefault(group => group.Frames[0].Primitives.Length == kinds
                    && group.Frames[0].Primitives.Zip(frame.Primitives).All(static pair => pair.First.Kind == pair.Second.Kind) && fits(group.Reference, values));
                if (group.Frames is null)
                    groups.Add(group = (values, []));
                group.Frames.Add(frame);
            }

            return groups.Select(static group => group.Frames.OrderBy(static frame => frame.Step).ToList());
        }

        static IEnumerable<List<Frame>> ByPictures(List<Frame> frames)
        {
            Dictionary<string, int> numbers = [];
            foreach (Frame frame in frames)
                numbers.TryAdd(PicturesKey(frame), numbers.Count);
            return frames.GroupBy(frame => numbers[PicturesKey(frame)] / MaximumCells).Select(static group => group.ToList());
        }
    }

    private static bool AreRectangles(List<Frame> frames) => frames.All(static frame => frame.Primitives.Length == 1 && IsUpright(frame.Primitives[0]))
        && frames.Select(CellKey).Distinct().Count() <= MaximumCells;

    private static double[][] ShapeOf(Frame frame) => frame.Primitives.SelectMany(Corners).Select(static corner => corner.ToArray()).ToArray();

    private static double[][] ColorsOf(Frame frame) => frame.Primitives.SelectMany(static primitive =>
        new[] { primitive.Color0, primitive.Color1, primitive.Color2, primitive.Color3 }.Take(primitive.Kind == 0 ? 4 : 3).Select(color =>
        primitive.RawTexture ? [OwnColor, OwnColor, OwnColor] : new double[] { color & 0xFF, (color >> 8) & 0xFF, (color >> 16) & 0xFF })).ToArray();

    /// <summary>What an element shows at a step.</summary>
    private sealed record Frame(int Step, ScenePrimitive[] Primitives, Picture[] Pictures);

    /// <summary>The part of the video memory that a primitive shows.</summary>
    private sealed record Picture(int Left, int Top, ScenePicture Content, int Number)
    {
        public int Width => Content.Image.Width;
        public int Height => Content.Image.Height;
    }

    /// <summary>Gives the same number to the same picture.</summary>
    private sealed class PictureReader(SceneVideoMemory memory)
    {
        private readonly Dictionary<(int, ushort, ushort, int, int, int, int), Picture> _read = [];
        private readonly Dictionary<string, int> _numbers = [];

        public Picture Read(ScenePrimitive primitive)
        {
            ushort[] uvs = [primitive.Uv0, primitive.Uv1, primitive.Uv2, primitive.Uv3];
            if (primitive.Kind != 0)
                uvs = uvs[..3];
            int left = uvs.Min(static uv => uv & 0xFF), top = uvs.Min(static uv => uv >> 8);
            int width = uvs.Max(static uv => uv & 0xFF) - left + 1, height = uvs.Max(static uv => uv >> 8) - top + 1;
            var key = (memory.Version, primitive.TexturePage, primitive.Clut, left, top, width, height);
            if (!_read.TryGetValue(key, out Picture? picture))
            {
                ScenePicture content = memory.Read(primitive.TexturePage, primitive.Clut, left, top, width, height);
                string bytes = $"{width}x{height}:{Convert.ToBase64String(content.Image.Rgba)}:{string.Concat(content.IsBlended.Select(static blended => blended ? '1' : '0'))}";
                _numbers.TryAdd(bytes, _numbers.Count);
                _read[key] = picture = new Picture(left, top, content, _numbers[bytes]);
            }

            return picture;
        }
    }

    private static bool IsFlat(ScenePrimitive primitive)
    {
        SceneCorners corners = primitive.Vertices;
        return corners.P0 == corners.P1 && corners.P1 == corners.P2;
    }

    private static IEnumerable<SceneLayer> Build(SceneRecording recording, string name, List<Frame> frames, SceneSpace space, VsExeConstants constants)
    {
        (Sheet sheet, IReadOnlyList<ShapeFit> shapes) = AreRectangles(frames)
            ? (Sheet.OfRectangles(frames), Enumerable.Repeat(ShapeFit.None, frames.Count).ToArray())
            : OfMesh(frames, Refuse);
        (double[][] colors, double[][] factors) = FitColors(frames, Refuse);

        int first = frames[0].Step, end = frames[^1].Step + 1;
        var position = new double[end - first][];
        var angles = new double[end - first][];
        var scale = new double[end - first][];
        var color = new double[end - first][];
        var cell = new double[end - first][];
        var visible = new double[end - first][];
        int at = -1;
        for (int step = first; step < end; step++)
        {
            bool isShown = at + 1 < frames.Count && frames[at + 1].Step == step;
            if (isShown)
                at++;
            int index = step - first;
            SceneCamera camera = recording.Steps[frames[at].Step].Camera;
            (ScenePlace origin, SceneTurn turn, ScenePlace own) = frames[at].Primitives[0].Placement is { } placement
                ? InWorld(placement, camera, space) : OnScreen(camera, space, constants);
            ShapeFit shape = shapes[at];
            ScenePlace offset = turn.Turn(new ScenePlace(shape.Offset.X * own.X, shape.Offset.Y * own.Y, shape.Offset.Z * own.Z));
            (ScenePlace place, double nearer) = space.MoveInDepth(origin, camera, frames[at].Primitives[0].DepthOffset);
            position[index] = (place + offset * nearer).ToArray();
            angles[index] = turn.ToAngles();
            scale[index] = [own.X * shape.Scale.X * nearer, own.Y * shape.Scale.Y * nearer, own.Z * shape.Scale.Z * nearer];
            color[index] = factors[at];
            cell[index] = [sheet.CellOf[at]];
            visible[index] = [isShown ? 1 : 0];
        }

        IReadOnlyList<SceneFace> faces = sheet.Faces(colors);
        foreach (SceneBlend blend in Enum.GetValues<SceneBlend>())
        {
            if (sheet.Picture(blend, frames[0].Primitives[0]) is not { } picture)
                continue;
            yield return new SceneLayer(
                name + (blend == SceneBlend.Alpha ? "" : "-" + blend.ToString().ToLowerInvariant()), blend, picture, sheet.CellCount, faces, first, end,
                SceneKeys.Reduce(position, SceneKeys.PlaceTolerance, first),
                SceneKeys.Reduce(SceneKeys.Unwrap(angles), SceneKeys.AngleTolerance, first),
                SceneKeys.Reduce(scale, 1 / 256.0, first),
                SceneKeys.Reduce(color, SceneKeys.ColorTolerance, first),
                Steps(cell), Steps(visible));
        }

        IReadOnlyList<SceneKey> Steps(double[][] values) => values.Select((value, index) => new SceneKey(first + index, value, true))
            .Where((key, index) => index == 0 || key.Value[0] != values[index - 1][0]).ToArray();

        NotSupportedException Refuse(string reason) => new($"'{recording.Name}': the element {name} {reason}.");
    }

    private static (ScenePlace Origin, SceneTurn Turn, ScenePlace Scale) InWorld(ScenePlacement placement, SceneCamera camera, SceneSpace space)
    {
        SceneTurn turn = SceneTurn.FromGame(placement.Angles);
        return (space.Place(placement.Position), placement.FacesCamera ? SceneSpace.Orientation(camera).Then(turn) : turn,
            new ScenePlace(placement.Scale.X / 4096.0, placement.Scale.Y / 4096.0, placement.Scale.Z / 4096.0));
    }

    private static (ScenePlace Origin, SceneTurn Turn, ScenePlace Scale) OnScreen(SceneCamera camera, SceneSpace space, VsExeConstants constants)
    {
        (ScenePlace middle, double pixel) = space.Screen(camera, constants);
        return (middle, SceneSpace.CenteredOrientation(camera, constants), new ScenePlace(pixel, pixel, pixel));
    }

    private static (int, SceneCorners) CellKey(Frame frame) => (frame.Pictures[0].Number, frame.Primitives[0].Vertices);

    /// <summary>A rectangle along x and y, with the picture along it.</summary>
    private static bool IsUpright(ScenePrimitive primitive)
    {
        SceneCorners corners = primitive.Vertices;
        return primitive.Kind == 0 && corners.P0.Y == corners.P1.Y && corners.P2.Y == corners.P3.Y && corners.P0.X == corners.P2.X && corners.P1.X == corners.P3.X
            && corners.P0.Z == 0 && corners.P1.Z == 0 && corners.P2.Z == 0 && corners.P3.Z == 0
            && (primitive.Uv0 & 0xFF) == (primitive.Uv2 & 0xFF) && (primitive.Uv1 & 0xFF) == (primitive.Uv3 & 0xFF)
            && primitive.Uv0 >> 8 == primitive.Uv1 >> 8 && primitive.Uv2 >> 8 == primitive.Uv3 >> 8
            && (primitive.Uv0 & 0xFF) < (primitive.Uv1 & 0xFF) && primitive.Uv0 >> 8 < primitive.Uv2 >> 8;
    }

    /// <summary>How a shape comes from the one of the mesh: it is scaled, then moved.</summary>
    private readonly record struct ShapeFit(ScenePlace Scale, ScenePlace Offset)
    {
        public static readonly ShapeFit None = new(new ScenePlace(1, 1, 1), default);
    }

    /// <summary>How a shape comes from another one, or null when it does not.</summary>
    private static ShapeFit? FitShape(double[][] reference, double[][] shape)
    {
        var scale = new double[3];
        var offset = new double[3];
        for (int axis = 0; axis < 3; axis++)
        {
            int low = 0, high = 0;
            for (int corner = 1; corner < reference.Length; corner++)
            {
                if (reference[corner][axis] < reference[low][axis])
                    low = corner;
                if (reference[corner][axis] > reference[high][axis])
                    high = corner;
            }

            double width = reference[high][axis] - reference[low][axis];
            scale[axis] = width == 0 ? 1 : (shape[high][axis] - shape[low][axis]) / width;
            offset[axis] = shape[low][axis] - reference[low][axis] * scale[axis];
            for (int corner = 0; corner < reference.Length; corner++)
            {
                if (Math.Abs(reference[corner][axis] * scale[axis] + offset[axis] - shape[corner][axis]) > 2 * SceneKeys.PlaceTolerance)
                    return null;
            }
        }

        return new ShapeFit(new ScenePlace(scale[0], scale[1], scale[2]), new ScenePlace(offset[0], offset[1], offset[2]));
    }

    private static (Sheet, IReadOnlyList<ShapeFit>) OfMesh(List<Frame> frames, Func<string, Exception> refuse)
    {
        double[][][] shapes = frames.Select(ShapeOf).ToArray();
        double[][] reference = shapes.MaxBy(static shape => Enumerable.Range(0, 3).Sum(axis => shape.Max(corner => corner[axis]) - shape.Min(corner => Math.Min(corner[axis], 0))))!;
        Sheet sheet = Sheet.OfMesh(frames, reference.Select(static corner => new ScenePlace(corner[0], corner[1], corner[2])).ToArray());
        if (sheet.IsTooLarge)
            throw refuse("has pictures too large for a texture");
        return (sheet, shapes.Select(shape => FitShape(reference, shape) ?? throw refuse("moves its corners on their own")).ToArray());
    }

    /// <summary>The corners of the picture of a primitive, from the corner of what it shows.</summary>
    private static (int X, int Y)[] PictureCorners(ScenePrimitive primitive, Picture picture)
        => new[] { primitive.Uv0, primitive.Uv1, primitive.Uv2, primitive.Uv3 }.Take(primitive.Kind == 0 ? 4 : 3)
            .Select(uv => ((uv & 0xFF) - picture.Left, (uv >> 8) - picture.Top)).ToArray();

    /// <summary>The same for two primitives that show the same picture the same way.</summary>
    private static string PictureKey(Frame frame, int index)
        => $"{frame.Pictures[index].Number}:{string.Join(' ', PictureCorners(frame.Primitives[index], frame.Pictures[index]))}";

    private static string PicturesKey(Frame frame) => string.Join(',', Enumerable.Range(0, frame.Primitives.Length).Select(index => PictureKey(frame, index)));

    private static IEnumerable<ScenePlace> Corners(ScenePrimitive primitive)
    {
        SceneCorners corners = primitive.Vertices;
        ScenePoint[] points = primitive.Kind == 0 ? [corners.P0, corners.P1, corners.P2, corners.P3] : [corners.P0, corners.P1, corners.P2];
        return points.Select(static point => new ScenePlace(point.X, -point.Y, -point.Z));
    }

    /// <summary>What multiplies colours to make other ones, by channel, or null when they are not made that way.</summary>
    private static double[]? FitColor(double[][] reference, double[][] colors)
    {
        var factors = new double[3];
        for (int channel = 0; channel < 3; channel++)
        {
            int high = 0;
            for (int corner = 1; corner < reference.Length; corner++)
            {
                if (reference[corner][channel] > reference[high][channel])
                    high = corner;
            }

            factors[channel] = reference[high][channel] == 0 ? 1 : colors[high][channel] / reference[high][channel];
            for (int corner = 0; corner < reference.Length; corner++)
            {
                if (Math.Abs(reference[corner][channel] * factors[channel] - colors[corner][channel]) > 2 * SceneKeys.ColorTolerance)
                    return null;
            }
        }

        return factors;
    }

    /// <summary>The colours of the mesh, and what multiplies them at each step.</summary>
    private static (double[][] Mesh, double[][] Factors) FitColors(List<Frame> frames, Func<string, Exception> refuse)
    {
        double[][][] steps = frames.Select(ColorsOf).ToArray();
        double[][] reference = steps.MaxBy(static step => Enumerable.Range(0, 3).Sum(channel => step.Max(color => color[channel])))!;
        // The colours of a mesh go up to 255; a brighter one is in the factor.
        double brightest = Math.Max(OwnColor, reference.Max(static color => color.Max()));
        double[][] factors = steps.Select(step => (FitColor(reference, step) ?? throw refuse("changes the colours of its corners on their own"))
            .Select(factor => factor * brightest).ToArray()).ToArray();
        return (reference.Select(color => color.Select(value => value * 255 / brightest).ToArray()).ToArray(), factors);
    }

    /// <summary>The pictures of an element, in cells of the same size, and the mesh that shows the first one.</summary>
    private sealed class Sheet
    {
        // A cell keeps an empty line around it, so that the edge of a face never shows the next one.
        private const int Margin = 1;

        private readonly record struct Corner(ScenePlace Place, double X, double Y);

        private readonly int _width, _height;
        private readonly IReadOnlyList<Corner[]> _faces;
        private readonly List<(PsxImageDecoder.RgbaImage Image, bool[] IsBlended)> _cells;

        private Sheet(int width, int height, IReadOnlyList<Corner[]> faces, List<(PsxImageDecoder.RgbaImage, bool[])> cells, int[] cellOf)
            => (_width, _height, _faces, _cells, CellOf) = (width, height, faces, cells, cellOf);

        /// <summary>The cell of each frame.</summary>
        public int[] CellOf { get; }

        public int CellCount => _cells.Count;

        /// <summary>One rectangle that covers all those of the frames: each picture is at its place in its cell.</summary>
        public static Sheet OfRectangles(List<Frame> frames)
        {
            SceneCorners[] corners = frames.Select(static frame => frame.Primitives[0].Vertices).ToArray();
            int left = corners.Min(static c => Math.Min(c.P0.X, c.P1.X)), right = corners.Max(static c => Math.Max(c.P0.X, c.P1.X));
            int top = corners.Min(static c => Math.Min(c.P0.Y, c.P2.Y)), bottom = corners.Max(static c => Math.Max(c.P0.Y, c.P2.Y));
            // Pixels per unit, those of the finest picture.
            double across = frames.Max(static frame => (double)frame.Pictures[0].Width / Math.Max(1, Math.Abs(frame.Primitives[0].Vertices.P1.X - frame.Primitives[0].Vertices.P0.X)));
            double down = frames.Max(static frame => (double)frame.Pictures[0].Height / Math.Max(1, Math.Abs(frame.Primitives[0].Vertices.P2.Y - frame.Primitives[0].Vertices.P0.Y)));
            int width = (int)Math.Ceiling((right - left) * across), height = (int)Math.Ceiling((bottom - top) * down);
            var cells = new List<(PsxImageDecoder.RgbaImage, bool[])>();
            var numbers = new Dictionary<(int, SceneCorners), int>();
            var cellOf = new int[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                if (!numbers.TryGetValue(CellKey(frames[i]), out cellOf[i]))
                {
                    numbers[CellKey(frames[i])] = cellOf[i] = cells.Count;
                    cells.Add(Draw(frames[i]));
                }
            }

            double x0 = left, x1 = left + width / across, y0 = -top, y1 = -(top + height / down);
            Corner[] face = [new(new(x0, y0, 0), 0, 0), new(new(x1, y0, 0), width, 0), new(new(x0, y1, 0), 0, height), new(new(x1, y1, 0), width, height)];
            return new Sheet(width, height, [face], cells, cellOf);

            (PsxImageDecoder.RgbaImage, bool[]) Draw(Frame frame)
            {
                var rgba = new byte[width * height * 4];
                var isBlended = new bool[width * height];
                SceneCorners shape = frame.Primitives[0].Vertices;
                ScenePicture picture = frame.Pictures[0].Content;
                for (int y = 0; y < height; y++)
                {
                    double v = (top + (y + 0.5) / down - shape.P0.Y) / (shape.P2.Y - shape.P0.Y);
                    for (int x = 0; x < width; x++)
                    {
                        double u = (left + (x + 0.5) / across - shape.P0.X) / (shape.P1.X - shape.P0.X);
                        if (u is < 0 or >= 1 || v is < 0 or >= 1)
                            continue;
                        int from = (int)(v * picture.Image.Height) * picture.Image.Width + (int)(u * picture.Image.Width), to = y * width + x;
                        picture.Image.Rgba.AsSpan(from * 4, 4).CopyTo(rgba.AsSpan(to * 4));
                        isBlended[to] = picture.IsBlended[from];
                    }
                }

                return (new PsxImageDecoder.RgbaImage(width, height, rgba), isBlended);
            }
        }

        /// <summary>The pictures of the primitives one under the other, each one once; a cell for each set of pictures.</summary>
        /// <param name="corners">The corners of the mesh, in the order of the primitives.</param>
        public static Sheet OfMesh(List<Frame> frames, ScenePlace[] corners)
        {
            ScenePrimitive[] model = frames[0].Primitives;
            var tiles = new Dictionary<string, Tile>();
            var tileOf = new Tile[model.Length];
            var faces = new List<Corner[]>();
            int width = 0, height = 0, corner = 0;
            for (int i = 0; i < model.Length; i++)
            {
                string key = $"{model[i].Kind}/{string.Join('/', frames.Select(frame => PictureKey(frame, i)))}";
                if (!tiles.TryGetValue(key, out Tile? tile))
                {
                    tiles[key] = tile = Tile.Of(frames, i, height);
                    height += tile.Height + 2 * Margin;
                    width = Math.Max(width, tile.Width);
                }

                tileOf[i] = tile;
                faces.Add(tile.Corners.Select(point => new Corner(corners[corner++], Along(point.X, tile.Width), tile.Top + Margin + Along(point.Y, tile.Height))).ToArray());
            }

            var cells = new List<(PsxImageDecoder.RgbaImage, bool[])>();
            var numbers = new Dictionary<string, int>();
            var cellOf = new int[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                string key = PicturesKey(frames[i]);
                if (!numbers.TryGetValue(key, out cellOf[i]))
                {
                    numbers[key] = cellOf[i] = cells.Count;
                    cells.Add(Draw(frames[i]));
                }
            }

            return new Sheet(width, height, faces, cells, cellOf);

            // The last column of the picture is shown too: its two ends are its edges. One column is shown by its middle.
            static double Along(int column, int size) => size == 1 ? 0.5 : column * (double)size / (size - 1);

            (PsxImageDecoder.RgbaImage, bool[]) Draw(Frame frame)
            {
                var rgba = new byte[width * height * 4];
                var isBlended = new bool[width * height];
                var drawn = new HashSet<Tile>();
                for (int i = 0; i < tileOf.Length; i++)
                {
                    Tile tile = tileOf[i];
                    if (!drawn.Add(tile))
                        continue;
                    ScenePicture picture = frame.Pictures[i].Content;
                    (int X, int Y)[] shown = PictureCorners(frame.Primitives[i], frame.Pictures[i]);
                    for (int y = -Margin; y < tile.Height + Margin; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            // The edges go on around the picture.
                            (int column, int row) = tile.Source(shown, Math.Min(x, tile.Width - 1), Math.Clamp(y, 0, tile.Height - 1));
                            int from = Math.Clamp(row, 0, picture.Image.Height - 1) * picture.Image.Width + Math.Clamp(column, 0, picture.Image.Width - 1);
                            int to = (tile.Top + Margin + y) * width + x;
                            picture.Image.Rgba.AsSpan(from * 4, 4).CopyTo(rgba.AsSpan(to * 4));
                            isBlended[to] = picture.IsBlended[from];
                        }
                    }
                }

                return (new PsxImageDecoder.RgbaImage(width, height, rgba), isBlended);
            }
        }

        /// <summary>
        /// Where the pictures of a primitive are in the cells. The mesh keeps its coordinates when the cell changes: pictures that
        /// lie another way, or of another size, are laid again on one rectangle, as large as the largest one.
        /// </summary>
        private sealed record Tile(int Top, int Width, int Height, IReadOnlyList<(int X, int Y)> Corners, bool IsLaidAgain)
        {
            public static Tile Of(List<Frame> frames, int index, int top)
            {
                (int X, int Y)[][] corners = frames.Select(frame => PictureCorners(frame.Primitives[index], frame.Pictures[index])).ToArray();
                if (corners.All(shown => shown.SequenceEqual(corners[0])))
                    return new Tile(top, frames[0].Pictures[index].Width, frames[0].Pictures[index].Height, corners[0], false);

                int width = corners.Max(static shown => Length(shown[0], shown[1])) + 1, height = corners.Max(static shown => Length(shown[0], shown[2])) + 1;
                (int, int)[] laid = [(0, 0), (width - 1, 0), (0, height - 1), (width - 1, height - 1)];
                return new Tile(top, width, height, laid.Take(corners[0].Length).ToArray(), true);

                static int Length((int X, int Y) from, (int X, int Y) to) => Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
            }

            /// <summary>The pixel of a picture at a place of the tile.</summary>
            public (int X, int Y) Source(IReadOnlyList<(int X, int Y)> shown, int x, int y)
            {
                if (!IsLaidAgain)
                    return (x, y);
                double across = Width == 1 ? 0.5 : x / (Width - 1.0), down = Height == 1 ? 0.5 : y / (Height - 1.0);
                return (At(static point => point.X), At(static point => point.Y));

                int At(Func<(int X, int Y), int> axis)
                {
                    double first = axis(shown[0]), toRight = axis(shown[1]) - first, toBottom = axis(shown[2]) - first;
                    double both = shown.Count == 4 ? axis(shown[3]) - first - toRight - toBottom : 0;
                    return (int)Math.Round(first + toRight * across + toBottom * down + both * across * down);
                }
            }
        }

        private int CellWidth => _width + 2 * Margin;

        public bool IsTooLarge => CellWidth * CellCount > MaximumTextureSize || _height + 2 * Margin > MaximumTextureSize;

        /// <summary>The faces, over the first cell. Their coordinates go from 0 to 1 over the whole picture.</summary>
        public IReadOnlyList<SceneFace> Faces(double[][] colors)
        {
            int corner = 0;
            return _faces.Select(face => new SceneFace(face.Select(point =>
            {
                double[] color = colors[corner++];
                return new SceneCorner(point.Place, (Margin + point.X) / (CellWidth * CellCount), (Margin + point.Y) / (_height + 2 * Margin),
                    Round(color[0]), Round(color[1]), Round(color[2]));
            }).ToArray())).ToArray();

            static byte Round(double value) => (byte)Math.Clamp(Math.Round(value), 0, 255);
        }

        /// <summary>
        /// The pixels drawn with a blend, or null when there are none. A pixel that does not mix replaces what is behind; the others
        /// follow the mode of the texture page: half of each, added, subtracted, or a quarter added.
        /// </summary>
        public PsxImageDecoder.RgbaImage? Picture(SceneBlend blend, ScenePrimitive primitive)
        {
            const byte half = 128, quarter = 64;
            (SceneBlend mode, byte weight) = (primitive.TexturePage >> 5 & 3) switch
            {
                0 => (SceneBlend.Alpha, half),
                1 => (SceneBlend.Additive, byte.MaxValue),
                2 => (SceneBlend.Subtractive, byte.MaxValue),
                _ => (SceneBlend.Additive, quarter),
            };
            int width = CellWidth * CellCount, height = _height + 2 * Margin;
            var rgba = new byte[width * height * 4];
            bool isEmpty = true;
            for (int cell = 0; cell < CellCount; cell++)
            {
                (PsxImageDecoder.RgbaImage image, bool[] isBlended) = _cells[cell];
                for (int i = 0; i < isBlended.Length; i++)
                {
                    bool mixes = primitive.SemiTransparent && isBlended[i];
                    if (image.Rgba[i * 4 + 3] == 0 || (mixes ? mode : SceneBlend.Alpha) != blend)
                        continue;
                    int to = ((i / _width + Margin) * width + cell * CellWidth + Margin + i % _width) * 4;
                    image.Rgba.AsSpan(i * 4, 3).CopyTo(rgba.AsSpan(to));
                    rgba[to + 3] = mixes ? weight : byte.MaxValue;
                    isEmpty = false;
                }
            }

            return isEmpty ? null : new PsxImageDecoder.RgbaImage(width, height, rgba);
        }
    }
}
