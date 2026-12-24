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

/// <summary>
/// Makes the meshes of a scene from what the game draws at each step. An element whose corners or colours change on their own
/// has no mesh that moves as a whole: it is refused.
/// </summary>
public static class SceneLayers
{
    // More pictures than that is not a picture that changes but one that slides.
    private const int MaximumCells = 32;

    private const int OwnColor = 128;

    /// <param name="memory">What the battle has loaded before the scene.</param>
    /// <exception cref="NotSupportedException">An element cannot be made; the message names it.</exception>
    public static IReadOnlyList<SceneLayer> Build(SceneRecording recording, SceneVideoMemory memory, SceneSpace space)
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
                ScenePrimitive[] primitives = shown.Primitives.ToArray();
                // A primitive without a surface shows nothing.
                if (primitives.All(IsFlat))
                    continue;
                frames[element].Add(new Frame(step, primitives, primitives.Select(reader.Read).ToArray()));
            }
        }

        return elements.Select((element, index) => (element, Frames: frames[index])).Where(static pair => pair.Frames.Count > 0)
            .SelectMany(pair => Build(recording, pair.element, pair.Frames, space)).ToArray();
    }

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
        SceneCorners corners = primitive.Placement is null ? primitive.Screen : primitive.Vertices;
        return corners.P0 == corners.P1 && corners.P1 == corners.P2;
    }

    private static IEnumerable<SceneLayer> Build(SceneRecording recording, SceneElement element, List<Frame> frames, SceneSpace space)
    {
        string name = $"{element.Entry}-{element.FirstPrimitive}" + (element.Instance > 0 ? $"-{element.Instance}" : "");
        if (frames.Any(static frame => frame.Primitives.Any(static primitive => primitive.Placement is null)))
            throw Refuse("is placed on the screen");
        if (frames.Any(frame => frame.Primitives.Any(primitive => primitive.TexturePage >> 5 != frames[0].Primitives[0].TexturePage >> 5
                || primitive.RawTexture != frames[0].Primitives[0].RawTexture)))
            throw Refuse("mixes several blend modes");

        (Sheet sheet, IReadOnlyList<ShapeFit> shapes) = frames.All(static frame => frame.Primitives.Length == 1 && IsUpright(frame.Primitives[0]))
            && frames.Select(static frame => CellKey(frame)).Distinct().Count() is var cells and <= MaximumCells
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
            ScenePlacement placement = frames[at].Primitives[0].Placement!;
            SceneTurn turn = SceneTurn.FromGame(placement.Angles);
            if (placement.FacesCamera)
                turn = SceneSpace.Orientation(camera).Then(turn);
            ShapeFit shape = shapes[at];
            ScenePlace own = new(placement.Scale.X / 4096.0, placement.Scale.Y / 4096.0, placement.Scale.Z / 4096.0);
            ScenePlace offset = turn.Turn(new ScenePlace(shape.Offset.X * own.X, shape.Offset.Y * own.Y, shape.Offset.Z * own.Z));
            (ScenePlace place, double nearer) = space.MoveInDepth(space.Place(placement.Position), camera, frames[at].Primitives[0].DepthOffset);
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

    private static (Sheet, IReadOnlyList<ShapeFit>) OfMesh(List<Frame> frames, Func<string, Exception> refuse)
    {
        ScenePrimitive[] model = frames[0].Primitives;
        if (frames.Any(frame => !frame.Primitives.Zip(model).All(static pair => pair.First.Kind == pair.Second.Kind
                && (pair.First.Uv0, pair.First.Uv1, pair.First.Uv2, pair.First.Uv3) == (pair.Second.Uv0, pair.Second.Uv1, pair.Second.Uv2, pair.Second.Uv3))))
            throw refuse("slides its picture");
        if (frames.Select(static frame => string.Join(',', frame.Pictures.Select(static picture => picture.Number))).Distinct().Count() > MaximumCells)
            throw refuse("has too many pictures");

        double[][][] shapes = frames.Select(static frame => frame.Primitives.SelectMany(Corners).Select(static corner => corner.ToArray()).ToArray()).ToArray();
        var scales = new double[3][];
        var offsets = new double[3][];
        var widest = new double[3][];
        for (int axis = 0; axis < 3; axis++)
        {
            double[][] values = shapes.Select(shape => shape.Select(corner => corner[axis]).ToArray()).ToArray();
            double[] reference = widest[axis] = values.MaxBy(static step => step.Max() - step.Min())!;
            int low = Array.IndexOf(reference, reference.Min()), high = Array.IndexOf(reference, reference.Max());
            double width = reference[high] - reference[low];
            scales[axis] = values.Select(step => width == 0 ? 1 : (step[high] - step[low]) / width).ToArray();
            offsets[axis] = values.Select((step, index) => step[low] - reference[low] * scales[axis][index]).ToArray();
            for (int index = 0; index < values.Length; index++)
            {
                if (values[index].Zip(reference).Any(pair => Math.Abs(pair.Second * scales[axis][index] + offsets[axis][index] - pair.First) > 2 * SceneKeys.PlaceTolerance))
                    throw refuse("moves its corners on their own");
            }
        }

        ScenePlace[] mesh = Enumerable.Range(0, widest[0].Length).Select(corner => new ScenePlace(widest[0][corner], widest[1][corner], widest[2][corner])).ToArray();
        return (Sheet.OfMesh(frames, mesh), frames.Select((_, index) => new ShapeFit(
            new ScenePlace(scales[0][index], scales[1][index], scales[2][index]),
            new ScenePlace(offsets[0][index], offsets[1][index], offsets[2][index]))).ToArray());
    }

    private static IEnumerable<ScenePlace> Corners(ScenePrimitive primitive)
    {
        SceneCorners corners = primitive.Vertices;
        ScenePoint[] points = primitive.Kind == 0 ? [corners.P0, corners.P1, corners.P2, corners.P3] : [corners.P0, corners.P1, corners.P2];
        return points.Select(static point => new ScenePlace(point.X, -point.Y, -point.Z));
    }

    /// <summary>The colours of the mesh, and what multiplies them at each step.</summary>
    private static (double[][] Mesh, double[][] Factors) FitColors(List<Frame> frames, Func<string, Exception> refuse)
    {
        bool isRaw = frames[0].Primitives[0].RawTexture;
        double[][][] steps = frames.Select(frame => frame.Primitives.SelectMany(static primitive =>
            new[] { primitive.Color0, primitive.Color1, primitive.Color2, primitive.Color3 }.Take(primitive.Kind == 0 ? 4 : 3)).Select(color =>
            isRaw ? [OwnColor, OwnColor, OwnColor] : new double[] { color & 0xFF, (color >> 8) & 0xFF, (color >> 16) & 0xFF }).ToArray()).ToArray();
        double[][] mesh = steps[0].Select(static _ => new double[3]).ToArray(), factors = steps.Select(static _ => new double[3]).ToArray();
        // The colours of a mesh go up to 255; a brighter one is in the factor.
        double brightest = Math.Max(OwnColor, steps.Max(static step => step.Max(static color => color.Max())));
        for (int channel = 0; channel < 3; channel++)
        {
            double[][] values = steps.Select(step => step.Select(color => color[channel]).ToArray()).ToArray();
            double[] reference = values.MaxBy(static step => step.Max())!;
            int high = Array.IndexOf(reference, reference.Max());
            for (int index = 0; index < values.Length; index++)
            {
                double factor = reference[high] == 0 ? 1 : values[index][high] / reference[high];
                if (values[index].Zip(reference).Any(pair => Math.Abs(pair.Second * factor - pair.First) > 2 * SceneKeys.ColorTolerance))
                    throw refuse("changes the colours of its corners on their own");
                factors[index][channel] = factor * brightest;
            }

            for (int corner = 0; corner < mesh.Length; corner++)
                mesh[corner][channel] = reference[corner] * 255 / brightest;
        }

        return (mesh, factors);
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

        /// <summary>The pictures of the primitives one under the other, each one once; a cell per palette.</summary>
        /// <param name="corners">The corners of the mesh, in the order of the primitives.</param>
        public static Sheet OfMesh(List<Frame> frames, ScenePlace[] corners)
        {
            Frame model = frames[0];
            var tops = new Dictionary<(ushort, ushort, int, int, int, int), int>();
            int width = model.Pictures.Max(static picture => picture.Width), height = 0;
            var faces = new List<Corner[]>();
            var topOf = new int[model.Primitives.Length];
            int corner = 0;
            for (int i = 0; i < model.Primitives.Length; i++)
            {
                ScenePrimitive primitive = model.Primitives[i];
                Picture picture = model.Pictures[i];
                var key = (primitive.TexturePage, primitive.Clut, picture.Left, picture.Top, picture.Width, picture.Height);
                if (!tops.TryGetValue(key, out int top))
                {
                    tops[key] = top = height;
                    height += picture.Height + 2 * Margin;
                }

                topOf[i] = top;
                ushort[] uvs = [primitive.Uv0, primitive.Uv1, primitive.Uv2, primitive.Uv3];
                faces.Add(uvs.Take(primitive.Kind == 0 ? 4 : 3).Select(uv => new Corner(corners[corner++],
                    Along((uv & 0xFF) - picture.Left, picture.Width), top + Margin + Along((uv >> 8) - picture.Top, picture.Height))).ToArray());
            }

            var cells = new List<(PsxImageDecoder.RgbaImage, bool[])>();
            var numbers = new Dictionary<string, int>();
            var cellOf = new int[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                string key = string.Join(',', frames[i].Pictures.Select(static picture => picture.Number));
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
                for (int i = 0; i < frame.Pictures.Length; i++)
                {
                    ScenePicture picture = frame.Pictures[i].Content;
                    for (int y = -Margin; y < picture.Image.Height + Margin; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            // The edges go on around the picture.
                            int from = Math.Clamp(y, 0, picture.Image.Height - 1) * picture.Image.Width + Math.Min(x, picture.Image.Width - 1);
                            int to = (topOf[i] + Margin + y) * width + x;
                            picture.Image.Rgba.AsSpan(from * 4, 4).CopyTo(rgba.AsSpan(to * 4));
                            isBlended[to] = picture.IsBlended[from];
                        }
                    }
                }

                return (new PsxImageDecoder.RgbaImage(width, height, rgba), isBlended);
            }
        }

        private int CellWidth => _width + 2 * Margin;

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
