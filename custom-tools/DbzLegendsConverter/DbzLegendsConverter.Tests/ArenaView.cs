using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>What a camera sees of the scenery of an arena: rays from its eye, with the sizes of the ground and of the panel.</summary>
internal static class ArenaView
{
    private const float GroundEdge = 4770.6f, PanelHalfWidth = 3584, PanelBottom = -28, PanelTop = 868;

    public enum Part
    {
        Ground,
        Backdrop,
        Sky,
    }

    /// <summary>A column of the picture, from its bottom to its top. Fails where the scenery stops, or shows above the backdrop.</summary>
    /// <param name="x">From -1 on the left to 1 on the right.</param>
    /// <param name="groundPlace">The middle of the ground.</param>
    public static Part[] Column(PerspectiveCameraComponent camera, Matrix pose, float aspect, Matrix backdrop, float x, Vector3 groundPlace = default)
    {
        float tangent = MathF.Tan(camera.FieldOfView / 2);
        Matrix toPanel = Matrix.Invert(backdrop);
        Vector3 eye = pose.Translation;
        return Enumerable.Range(0, 41).Select(i =>
        {
            float y = -1 + i / 20f + 2 * camera.PictureOffset.Y;
            Vector3 ray = Vector3.TransformNormal(new Vector3(x * tangent * aspect, y * tangent, -1), pose);
            Vector3 from = Vector3.Transform(eye, toPanel), way = Vector3.TransformNormal(ray, toPanel);
            // The panel faces the camera, on its +Z side.
            Vector3 hit = from + way * (-from.Z / way.Z);
            Vector3 ground = eye + ray * (-eye.Y / ray.Y);
            float reach = MathF.Max(MathF.Abs(ground.X - groundPlace.X), MathF.Abs(ground.Z - groundPlace.Z));
            if (hit.Y > PanelTop)
            {
                Assert.True(ray.Y >= 0 || reach > GroundEdge, "The ground shows above the backdrop.");
                return Part.Sky;
            }

            if (hit.Y >= PanelBottom)
            {
                Assert.InRange(MathF.Abs(hit.X), 0, PanelHalfWidth);
                return Part.Backdrop;
            }

            Assert.InRange(reach, 0, GroundEdge);
            return Part.Ground;
        }).ToArray();
    }
}
