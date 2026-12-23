using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsConverter;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using StbImageSharp;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class BattleArenaCloudTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    [Theory]
    [InlineData(1, 96, 32)]
    [InlineData(2, 96, 32)]
    [InlineData(3, 88, 40)]
    [InlineData(4, 96, 32)]
    [InlineData(5, 96, 32)]
    [InlineData(6, 96, 32)]
    [InlineData(7, 88, 40)]
    [InlineData(8, 96, 32)]
    public void Each_arena_has_a_cloud_sprite_centred_on_its_place(int arena, int width, int height)
    {
        var sprite = new SpriteData();
        sprite.Load(project.Json(BattleArenaCloudWriter.SpritePath(arena)));
        string png = Path.Combine(project.Output, TitleScreenAssetWriter.ImagesDirectory, BattleArenaCloudWriter.Name(arena) + ".png");
        ImageResult image = ImageResult.FromMemory(File.ReadAllBytes(png), ColorComponents.RedGreenBlueAlpha);

        Assert.Equal((width, height), (image.Width, image.Height));
        Assert.Equal(project.Flight.Clouds[arena - 1].Image.Rgba, image.Data);
        Assert.Equal(new Rectangle(0, 0, width, height), sprite.PositionInTexture);
        Assert.Equal(new Point(width / 2, height / 2), sprite.Origin);
        Assert.Equal(BattleArenaCloudWriter.SpritePath(arena), project.Files[sprite.Id]);
        Assert.Equal(
            Path.Combine(TitleScreenAssetWriter.ImagesDirectory, BattleArenaCloudWriter.Name(arena) + ".texture"),
            project.Files[sprite.SpriteSheetAssetId]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Each_arena_shows_its_80_clouds_at_the_places_of_the_game(int arena)
    {
        JToken[] nodes = project.Json(BattleArenaWriter.WorldPath(BattleArenaWriter.WorldName(arena)))["entity_references"]!
            .Select(node => node["entity"]!).Where(node => ((string)node["name"]!).StartsWith("cloud-")).ToArray();
        Assert.Equal(80, nodes.Length);
        for (int i = 0; i < nodes.Length; i++)
        {
            Assert.Contains($"\"{BattleArenaCloudWriter.Name(arena)}\"", nodes[i].ToString());
            var entity = new Entity();
            entity.Load((JObject)nodes[i]);
            var cloud = Assert.IsType<StaticSpriteComponent>(entity.RootComponent);
            GamePoint place = project.Flight.Constants.Clouds[i];
            Assert.Equal(new Vector3(place.X, -place.Y, -place.Z), cloud.LocalPosition);
            Assert.Equal(new Vector3(5, 5, 1), cloud.LocalScale);
            Assert.Equal((SpriteOrientationMode.FaceCamera, SpriteBlendMode.Additive, true), (cloud.OrientationMode, cloud.BlendMode, cloud.Translucent));
        }
    }
}
