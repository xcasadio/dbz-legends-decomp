using CasaEngine.Framework.Assets.Sprites;
using DbzLegendsConverter;
using Microsoft.Xna.Framework;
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
}
