using System.Buffers.Binary;
using DbzLegendsConverter;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>The effects of the battle that a scene shows.</summary>
public sealed class SceneSpritesTests
{
    private const uint Group = 0x80000000;

    /// <summary>A picture of two parts: 32 by 16, at the scale 1; then 8 by 8, at the scale 2.</summary>
    private static byte[] TwoParts()
    {
        var bytes = new byte[64];
        Write(0, 2, 10, 20, 120, 116, 0, 32, 16, 0x1000);
        Write(20, 0, 50, 60, 128, 128, 1 << 12, 0, 0, 0x2000);
        return bytes;

        void Write(int at, int count, byte u, byte v, byte x, byte y, int page, int width, int height, int scale)
        {
            // Only the first part has the count; the record of another one starts at the scale of the one before.
            if (count != 0)
                BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(at), count);
            (bytes[at + 4], bytes[at + 5], bytes[at + 6], bytes[at + 7]) = (u, v, x, y);
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(at + 10), (short)page);
            int transform = 12;
            if (width != 0)
            {
                BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(at + 12), (short)width);
                BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(at + 14), (short)height);
                transform = 16;
            }

            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(at + transform), 0);
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(at + transform + 4), (short)scale);
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(at + transform + 6), (short)scale);
        }
    }

    private static SceneDraw Draw(SceneSprite sprite)
    {
        byte[] bytes = TwoParts();
        return SceneSprites.Draw(7, sprite, (address, count) => bytes[(int)(address - Group)..][..count]);
    }

    private static (double, double, double, double) Box(ScenePrimitive primitive)
    {
        double unit = primitive.Placement!.Scale.X / 4096.0;
        return (primitive.Vertices.P0.X * unit, primitive.Vertices.P0.Y * unit, primitive.Vertices.P3.X * unit, primitive.Vertices.P3.Y * unit);
    }

    [Fact]
    public void The_first_part_of_a_picture_is_on_top()
    {
        SceneDraw draw = Draw(new SceneSprite(new ScenePoint(1, 2, 3), Group, 0, 0, 5));

        Assert.Equal(SceneSprites.FirstEntry + 7, draw.Entry);
        Assert.Equal(2, draw.Primitives.Count);
        Assert.Equal(20 << 8 | 10, draw.Primitives[1].Uv0);
        Assert.Equal(60 << 8 | 50, draw.Primitives[0].Uv0);
        Assert.All(draw.Primitives, static primitive => Assert.True(primitive.Placement!.FacesCamera));
        Assert.All(draw.Primitives, static primitive => Assert.Equal(new ScenePoint(1, 2, 3), primitive.Placement!.Position));
    }

    [Fact]
    public void The_scale_of_a_drawing_is_added_to_the_one_of_each_part()
    {
        (double left, double top, double right, double bottom) = Box(Draw(new SceneSprite(default, Group, 0, 0, 0)).Primitives[1]);
        (double, double, double, double) larger = Box(Draw(new SceneSprite(default, Group, 0x1000, 0x1000, 0)).Primitives[1]);
        (double, double, double, double) mirrored = Box(Draw(new SceneSprite(default, Group, 0, 0, 0, MirrorX: true)).Primitives[1]);

        Assert.Equal((32, 16), (right - left, bottom - top));
        Assert.Equal((left * 2, top * 2, right * 2, bottom * 2), larger);
        Assert.Equal((-left, top, -right, bottom), mirrored);
    }

    // The scene 6 shows effects of the battle, the scene 20 the dust that a fighter raises.
    [Theory]
    [InlineData(6, 6)]
    [InlineData(20, 20)]
    public void A_scene_shows_the_effects_of_the_battle(int number, int attacker)
    {
        SuperSceneConstants scenes = SuperSceneConstants.Read(GameData.File(ConverterInputs.VsExe));
        VsExeConstants constants = VsExeConstants.Read(GameData.File(ConverterInputs.VsExe));
        SceneActor Actor(int character) => new(character, File.ReadAllBytes(GameData.File(constants.FighterFiles[character - 1])));
        SuperSceneInfo info = scenes.Scenes[number - 1];
        SceneRecording recording = new SceneEvaluator(PsxExecutable.Open(GameData.File(ConverterInputs.VsExe)), File.ReadAllBytes(GameData.File(info.File)),
            info.Name, new SceneCast(Actor(attacker), Actor(4), [], [])).Run();

        SceneStep[] shown = recording.Steps.Where(static step => step.Effects.Count > 0).ToArray();
        Assert.NotEmpty(shown);
        Assert.All(shown, static step => Assert.Equal(step.Effects.Select(static effect => effect.Position), step.Sprites.Select(static sprite => sprite.Primitives[0].Placement!.Position)));
    }
}
