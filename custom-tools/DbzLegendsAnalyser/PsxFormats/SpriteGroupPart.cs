using System.Buffers.Binary;

namespace PsxTools;

/// <summary>
/// A sprite group with its first part, as DrawSpriteGroup (VS.EXE @ 0x80052DB4) reads it: the fighter archives and the
/// shadow of VS.EXE use the same record (docs/AT_FILE_FORMAT.md).
/// </summary>
/// <param name="TexturePage">Bits 0 to 8 of the page word; the size code of its high bits is resolved in the size.</param>
public readonly record struct SpriteGroupPart(
    uint PartCount, int U, int V, int LocalX, int LocalY, int TexturePage, int Width, int Height, int Rotation, int ScaleX, int ScaleY)
{
    /// <summary>The longest record: with an explicit size.</summary>
    public const int ByteCount = 24;

    /// <summary>1 in the scale fields.</summary>
    public const int NoScale = 0x1000;

    /// <summary>One part, not turned, at scale 1.</summary>
    public bool IsPlain => PartCount == 1 && Rotation == 0 && ScaleX == NoScale && ScaleY == NoScale && Width > 0 && Height > 0;

    public static SpriteGroupPart Read(ReadOnlySpan<byte> bytes)
    {
        int page = BinaryPrimitives.ReadUInt16LittleEndian(bytes[10..]);
        int width = page >> 9 & 0x78;
        int height = width;
        int transform = 12;
        if (width == 0)
        {
            width = BinaryPrimitives.ReadUInt16LittleEndian(bytes[12..]);
            height = BinaryPrimitives.ReadUInt16LittleEndian(bytes[14..]);
            transform = 16;
        }

        return new SpriteGroupPart(
            BinaryPrimitives.ReadUInt32LittleEndian(bytes), bytes[4], bytes[5], bytes[6], bytes[7], page & 0x1FF, width, height,
            BinaryPrimitives.ReadInt16LittleEndian(bytes[transform..]),
            BinaryPrimitives.ReadInt16LittleEndian(bytes[(transform + 4)..]),
            BinaryPrimitives.ReadInt16LittleEndian(bytes[(transform + 6)..]));
    }
}
