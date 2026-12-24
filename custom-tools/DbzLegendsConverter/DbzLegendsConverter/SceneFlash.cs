namespace DbzLegendsConverter;

/// <summary>One colour over the whole picture, for some steps of a scene.</summary>
/// <param name="Colors">Red, green, blue and opacity from 0 to 255, from <paramref name="FirstStep"/>.</param>
/// <param name="EndStep">The step that no longer shows it.</param>
public sealed record SceneFlash(SceneBlend Blend, int FirstStep, int EndStep, IReadOnlyList<SceneKey> Colors)
{
    // The size of the picture of the game.
    internal const int Width = 320, Height = 240;

    /// <summary>Whether a primitive covers the whole picture with one colour.</summary>
    /// <param name="picture">What its texture shows.</param>
    internal static bool Covers(ScenePrimitive primitive, ScenePicture picture) => CoversScreen(primitive)
        && primitive.Color0 == primitive.Color1 && primitive.Color0 == primitive.Color2 && primitive.Color0 == primitive.Color3 && ShowsOneColor(picture);

    internal static bool CoversScreen(ScenePrimitive primitive)
    {
        SceneCorners corners = primitive.Screen;
        return primitive is { Placement: null, Kind: 0 }
            && corners.P0 is { X: <= 0, Y: <= 0 } && corners.P1 is { X: >= Width, Y: <= 0 } && corners.P2 is { X: <= 0, Y: >= Height } && corners.P3 is { X: >= Width, Y: >= Height };
    }

    /// <summary>The console drops the fraction of a texture coordinate: the last column and the last row of a stretched picture are never reached.</summary>
    private static bool ShowsOneColor(ScenePicture picture)
    {
        int width = picture.Image.Width, columns = Math.Max(1, width - 1), rows = Math.Max(1, picture.Image.Height - 1);
        return Enumerable.Range(0, columns * rows).Select(index => index / columns * width + index % columns).All(pixel =>
            picture.IsBlended[pixel] == picture.IsBlended[0] && picture.Image.Rgba.AsSpan(pixel * 4, 4).SequenceEqual(picture.Image.Rgba.AsSpan(0, 4)));
    }

    /// <param name="shown">The primitive of each step that shows it, with its picture.</param>
    internal static IEnumerable<SceneFlash> Of(IReadOnlyList<(int Step, ScenePrimitive Primitive, ScenePicture Picture)> shown)
    {
        for (int start = 0, end; start < shown.Count; start = end)
        {
            SceneBlend blend = BlendOf(shown[start].Primitive, shown[start].Picture);
            for (end = start + 1; end < shown.Count && shown[end].Step == shown[end - 1].Step + 1 && BlendOf(shown[end].Primitive, shown[end].Picture) == blend;)
                end++;
            double[][] colors = shown.Skip(start).Take(end - start).Select(static step => ColorOf(step.Primitive, step.Picture)).ToArray();
            yield return new SceneFlash(blend, shown[start].Step, shown[end - 1].Step + 1, SceneKeys.Reduce(colors, SceneKeys.ColorTolerance, shown[start].Step));
        }
    }

    private static bool IsBlended(ScenePrimitive primitive, ScenePicture picture) => primitive.SemiTransparent && picture.IsBlended[0];

    // The four modes of the console: half of each, added, taken away, a quarter added.
    private static int ModeOf(ScenePrimitive primitive) => (primitive.TexturePage >> 5) & 3;

    private static SceneBlend BlendOf(ScenePrimitive primitive, ScenePicture picture) => !IsBlended(primitive, picture) ? SceneBlend.Alpha : ModeOf(primitive) switch
    {
        0 => SceneBlend.Alpha,
        2 => SceneBlend.Subtractive,
        _ => SceneBlend.Additive,
    };

    private static double[] ColorOf(ScenePrimitive primitive, ScenePicture picture)
    {
        byte[] texel = picture.Image.Rgba;
        double part = IsBlended(primitive, picture) && ModeOf(primitive) == 3 ? 0.25 : 1;
        double opacity = texel[3] == 0 ? 0 : IsBlended(primitive, picture) && ModeOf(primitive) == 0 ? 127.5 : 255;
        return [Channel(0), Channel(1), Channel(2), opacity];

        // 128 shows the texture with its own colours.
        double Channel(int channel) => primitive.RawTexture ? texel[channel] * part : Math.Min(255, texel[channel] * ((primitive.Color0 >> (8 * channel)) & 0xFF) / 128.0) * part;
    }
}
