using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Models;
using Microsoft.Xna.Framework;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class AuraProjectTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    private AuraSource Source => project.KiAttacks.Aura;

    private StaticModelMesh Mesh(string name)
    {
        var model = new StaticModel();
        model.Load(project.Json(AuraWriter.PathOf(name) + ".staticModel"));
        StaticModelMesh mesh = Assert.Single(model.Meshes);
        Assert.EndsWith(AuraWriter.MaterialName(0) + ".material", project.Files[mesh.MaterialAssetId]);
        return mesh;
    }

    // A form has 10 blades: a triangle, two quadrilaterals, and one with two vertices at the same place.
    [Theory]
    [InlineData("aura-motion", 62, 40, 60)]
    [InlineData("aura-upright", 62, 40, 60)]
    [InlineData("aura-trail", 15, 8, 16)]
    public void A_model_has_the_faces_of_the_game(string name, int vertices, int faces, int triangles)
    {
        AuraModel model = new[] { Source.Motion, Source.Upright, Source.Trail }.Single(model => model.Name == name);

        Assert.Equal((vertices, faces), (model.Vertices.Count, model.Faces.Count));
        Assert.Equal(triangles * 3, Mesh(name).GetIndices().Count);
    }

    [Fact]
    public void The_lying_models_point_to_the_front_and_the_upright_one_goes_up()
    {
        Vector3[] motion = Places("aura-motion"), trail = Places("aura-trail"), upright = Places("aura-upright");

        Assert.Equal((-68, 130), (motion.Min(place => place.Z), motion.Max(place => place.Z)));
        Assert.Equal((-50, 950), (trail.Min(place => place.Z), trail.Max(place => place.Z)));
        Assert.Equal((-83, 160), (upright.Min(place => place.Y), upright.Max(place => place.Y)));

        Vector3[] Places(string name) => Mesh(name).GetVertices().Select(vertex => vertex.Position).ToArray();
    }

    [Fact]
    public void Only_the_foot_of_the_upright_form_is_dark()
    {
        StaticModelMesh upright = Mesh("aura-upright");
        for (int i = 0; i < upright.GetVertices().Count; i++)
        {
            bool isFoot = upright.GetVertices()[i].Position.Y == -83;
            Assert.Equal(isFoot ? Color.Black : Color.White, upright.GetColors()[i]);
        }

        Assert.All(Mesh("aura-motion").GetColors(), color => Assert.Equal(Color.White, color));
    }

    [Fact]
    public void The_trail_fades_out_to_its_edges_and_to_its_end()
    {
        StaticModelMesh trail = Mesh("aura-trail");

        // The front, the middle and the end, on the axis then on the edge of a blade.
        foreach ((Vector3 place, int shade) in trail.GetVertices().Select(vertex => vertex.Position).Zip(trail.GetColors().Select(color => (int)color.R)))
        {
            bool isAxis = place is { X: 0, Y: 0 };
            int expected = place.Z switch { -50 => isAxis ? 255 : 85, 450 => isAxis ? 127 : 42, _ => 0 };
            Assert.InRange(shade, expected - 1, expected + 1);
        }
    }

    [Fact]
    public void The_ten_colours_are_added_to_the_scene()
    {
        for (int color = 0; color < KiAttackConstants.AuraColorCount; color++)
        {
            var material = new MaterialAsset();
            material.Load(project.Json(AuraWriter.PathOf(AuraWriter.MaterialName(color)) + ".material"));

            Assert.Empty(material.Validate());
            Assert.Equal(("Additive", "PointClamp"), (material.BlendStateName, material.SamplerStateName));
            Assert.True(material.GetPropertyValueOrDefault("base_color_texture").TryGetTextureId(out Guid texture));
            Assert.Contains(AuraWriter.MaterialName(color), project.Files[texture]);
        }

        // The brightest colour of the picture: red for the fighter 1.
        Assert.Equal((255, 0, 0), Brightest(0));
        Assert.Equal((0, 255, 255), Brightest(8));
        Assert.Equal(10, Source.Pictures.Select(picture => Convert.ToHexString(picture.Rgba)).Distinct().Count());
    }

    private (int, int, int) Brightest(int color)
    {
        PsxImageDecoder.RgbaImage image = Source.Pictures[color];
        return Enumerable.Range(0, image.Width * image.Height).Select(i => ((int)image.Rgba[i * 4], (int)image.Rgba[i * 4 + 1], (int)image.Rgba[i * 4 + 2]))
            .MaxBy(pixel => pixel.Item1 + pixel.Item2 + pixel.Item3);
    }
}
