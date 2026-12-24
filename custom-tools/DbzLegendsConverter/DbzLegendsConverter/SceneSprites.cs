using System.Buffers.Binary;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>What one drawing of the effects of the battle asks for.</summary>
/// <param name="Position">The origin of the picture, in the world.</param>
/// <param name="Group">The address of the parts of the picture.</param>
/// <param name="ScaleX">What is added to the scale of each part, 4096 for 1.</param>
/// <param name="Nearer">The places it is moved towards the camera in the depth table.</param>
/// <param name="MirrorX">Drawn from right to left.</param>
/// <param name="MirrorY">Drawn upside down.</param>
public readonly record struct SceneSprite(ScenePoint Position, uint Group, int ScaleX, int ScaleY, int Nearer, bool MirrorX = false, bool MirrorY = false);

/// <summary>
/// The pictures of the effects of the battle, as primitives that face the camera (DrawSpriteGroup @ 0x80052DB4): a scene then
/// writes them as its own elements.
/// </summary>
public static class SceneSprites
{
    /// <summary>The numbers of the entries of these pictures start here; those of a scene file stop at 63.</summary>
    public const int FirstEntry = 1000;

    // The corners are kept in eighths of a unit, since a picture is turned and scaled.
    private const int Fraction = 8, MaximumParts = 16;

    private const uint OwnColor = 0x808080;

    /// <param name="id">The number of the effect in the scene.</param>
    /// <param name="read">Reads bytes at an address of the game.</param>
    public static SceneDraw Draw(int id, SceneSprite sprite, Func<uint, int, byte[]> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(read(sprite.Group, sizeof(uint)));
        if (count is 0 or > MaximumParts)
            throw new InvalidDataException($"The picture at 0x{sprite.Group:X8} has {count} parts.");

        var parts = new ScenePrimitive[count];
        var placement = new ScenePlacement(sprite.Position, default, new ScenePoint(4096 / Fraction, 4096 / Fraction, 4096 / Fraction), FacesCamera: true);
        uint address = sprite.Group;
        for (int i = 0; i < parts.Length; i++)
        {
            byte[] bytes = read(address, SpriteGroupPart.ByteCount);
            const int palette = 8, page = 10;
            // The first part is on top: it is drawn last.
            parts[^(i + 1)] = Part(SpriteGroupPart.Read(bytes), BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(palette)), sprite, placement);
            bool hasSize = (BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(page)) >> 9 & 0x78) == 0;
            address += hasSize ? 20u : 16u;
        }

        return new SceneDraw(FirstEntry + id, 0, 0, parts);
    }

    private static ScenePrimitive Part(SpriteGroupPart part, ushort palette, SceneSprite sprite, ScenePlacement placement)
    {
        // The console draws the last column of a picture too, whose number is one less than the width.
        int left = part.LocalX - FighterArchiveLoader.LocalOrigin, top = part.LocalY - FighterArchiveLoader.LocalOrigin;
        int right = left + part.Width, bottom = top + part.Height;
        (double sin, double cos) = Math.SinCos(part.Rotation * Math.Tau / SceneMath.Turn);
        double across = (part.ScaleX + sprite.ScaleX) / (double)SpriteGroupPart.NoScale * (sprite.MirrorX ? -Fraction : Fraction);
        double down = (part.ScaleY + sprite.ScaleY) / (double)SpriteGroupPart.NoScale * (sprite.MirrorY ? -Fraction : Fraction);
        return new ScenePrimitive(
            0, placement, new SceneCorners(Corner(left, top), Corner(right, top), Corner(left, bottom), Corner(right, bottom)), default,
            OwnColor, OwnColor, OwnColor, OwnColor, Uv(0, 0), Uv(part.Width - 1, 0), Uv(0, part.Height - 1), Uv(part.Width - 1, part.Height - 1),
            palette, (ushort)part.TexturePage, SemiTransparent: true, RawTexture: false, null, -sprite.Nearer);

        ScenePoint Corner(int x, int y) => new((int)Math.Round((x * cos - y * sin) * across), (int)Math.Round((x * sin + y * cos) * down), 0);

        ushort Uv(int x, int y) => (ushort)((part.U + x & 0xFF) | (part.V + y & 0xFF) << 8);
    }
}
