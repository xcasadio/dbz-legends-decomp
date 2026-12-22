namespace PsxTools;

/// <summary>One entry of the TITLE.B load script: seven little-endian words (docs/TITLE_B_FILE_FORMAT_ANALYSIS.md).</summary>
public readonly record struct TitleBLoadEntry(
    uint Kind,
    uint DataOffset,
    uint VramX,
    uint VramY,
    uint WidthWords,
    uint Height,
    uint IsClutFlag)
{
    public bool IsCompressed => Kind == 0;
    public bool IsClut => IsClutFlag != 0;
    public int ByteCount => checked((int)(WidthWords * Height * 2));
}

/// <summary>One 20-byte sprite record of a TITLE.B sprite group.</summary>
public readonly record struct TitleBSprite(
    byte U,
    byte V,
    byte LocalX,
    byte LocalY,
    ushort ClutId,
    ushort PackedTPage,
    ushort Width,
    ushort Height,
    ushort RotZ,
    ushort Aux,
    ushort ScaleX,
    ushort ScaleY)
{
    public int TPage => PackedTPage & 0x1FF;
    public int TPageX => TPage & 0xF;
    public int TPageY => (TPage >> 4) & 1;
    public int ColorMode => (TPage >> 7) & 3;
    public int ClutVramX => (ClutId & 0x3F) * 16;
    public int ClutVramY => (ClutId >> 6) & 0x1FF;
}

/// <summary>A sprite group of TITLE.B. <see cref="Index"/> is its position in the group table.</summary>
public sealed record TitleBSpriteGroup(int Index, IReadOnlyList<TitleBSprite> Sprites);

/// <summary>An image of the load script decoded with its CLUT, and where the load script puts both in VRAM.</summary>
public sealed record TitleBAtlas(
    int ImageEntryIndex,
    int ClutEntryIndex,
    PsxImageDecoder.RgbaImage Image,
    PsxImageDecoder.PsxPixelMode PixelMode,
    int VramX16,
    int VramY,
    int ClutVramX,
    int ClutVramY)
{
    public int PixelX => PixelMode switch
    {
        PsxImageDecoder.PsxPixelMode.Bpp4 => VramX16 * 4,
        PsxImageDecoder.PsxPixelMode.Bpp8 => VramX16 * 2,
        _ => VramX16
    };
}

/// <summary>Where a sprite's pixels start in one of the atlases.</summary>
public readonly record struct TitleBSpriteSource(TitleBAtlas Atlas, int X, int Y);

/// <summary>
/// Reads SUB\TITLE.B. The file starts with two offsets: word0 -> sprite-group table, word1 -> 6-entry image load script.
/// Shared by the TITLE.B viewer and the CasaEngine converter, so the format has one reader. Moved from
/// DbzLegendsAnalyser/Viewers/TITLE_B_View.cs with its bounds handling unchanged.
/// </summary>
public static class TitleBLoader
{
    private const int LoadEntrySize = 28;
    private const int SpriteSize = 20;

    /// <summary>The (image, CLUT) load-script entry pairs: background 320x240 8bpp, logo and UI 256x256 8bpp,
    /// memory-card messages 256x128 4bpp LZSS.</summary>
    public static readonly IReadOnlyList<(int ImageIndex, int ClutIndex)> AtlasEntryPairs = new[] { (0, 1), (2, 3), (4, 5) };

    /// <summary>The load script, or an empty list when the header does not point at one.</summary>
    public static IReadOnlyList<TitleBLoadEntry> ReadLoadEntries(byte[] file)
    {
        if (file.Length < 8)
            return Array.Empty<TitleBLoadEntry>();

        int loadScriptOffset = checked((int)BitConverter.ToUInt32(file, 0x04));
        if (loadScriptOffset < 0 || loadScriptOffset + 4 > file.Length)
            return Array.Empty<TitleBLoadEntry>();

        int rawEntryCount = checked((int)BitConverter.ToUInt32(file, loadScriptOffset));
        if (rawEntryCount <= 0)
            return Array.Empty<TitleBLoadEntry>();

        int maxEntryCount = (file.Length - loadScriptOffset - 4) / LoadEntrySize;
        int entryCount = Math.Min(rawEntryCount, maxEntryCount);
        if (entryCount <= 0)
            return Array.Empty<TitleBLoadEntry>();

        var entries = new List<TitleBLoadEntry>(entryCount);
        for (int i = 0; i < entryCount; i++)
        {
            int entryOffset = loadScriptOffset + 4 + i * LoadEntrySize;
            entries.Add(new TitleBLoadEntry(
                BitConverter.ToUInt32(file, entryOffset + 0),
                BitConverter.ToUInt32(file, entryOffset + 4),
                BitConverter.ToUInt32(file, entryOffset + 8),
                BitConverter.ToUInt32(file, entryOffset + 12),
                BitConverter.ToUInt32(file, entryOffset + 16),
                BitConverter.ToUInt32(file, entryOffset + 20),
                BitConverter.ToUInt32(file, entryOffset + 24)));
        }

        return entries;
    }

    /// <summary>
    /// Decodes the image entry <paramref name="imageIndex"/> with the CLUT entry <paramref name="clutIndex"/>, palette 0.
    /// Null when an index is out of range or the entries are not an image and a CLUT.
    /// </summary>
    /// <param name="hardwareTransparency">True: a texel is transparent when its CLUT colour is 0x0000, as on the console
    /// (<see cref="PsxImageDecoder.PsxImageFormat.HardwareTransparency"/>). False: index 0 is transparent, the viewer's
    /// historical convention.</param>
    /// <exception cref="InvalidDataException">An entry points outside the file.</exception>
    public static TitleBAtlas? DecodeAtlas(
        byte[] file,
        IReadOnlyList<TitleBLoadEntry> entries,
        int imageIndex,
        int clutIndex,
        bool hardwareTransparency = false)
    {
        if ((uint)imageIndex >= (uint)entries.Count || (uint)clutIndex >= (uint)entries.Count)
            return null;

        TitleBLoadEntry imageEntry = entries[imageIndex];
        TitleBLoadEntry clutEntry = entries[clutIndex];
        if (imageEntry.IsClut || !clutEntry.IsClut)
            return null;

        PsxImageDecoder.PsxClut clut = ReadClut(file, clutEntry);
        PsxImageDecoder.PsxPixelMode pixelMode = clut.ColorsPerPalette == 16
            ? PsxImageDecoder.PsxPixelMode.Bpp4
            : PsxImageDecoder.PsxPixelMode.Bpp8;

        byte[] imageData = ReadImageData(file, imageEntry);
        PsxImageDecoder.RgbaImage image = PsxImageDecoder.DecodeToRgba(
            imageData,
            new PsxImageDecoder.PsxImageLayout((int)imageEntry.WidthWords, (int)imageEntry.Height),
            new PsxImageDecoder.PsxImageFormat(pixelMode, HardwareTransparency: hardwareTransparency),
            clut,
            0);

        return new TitleBAtlas(
            imageIndex,
            clutIndex,
            image,
            pixelMode,
            checked((int)imageEntry.VramX),
            checked((int)imageEntry.VramY),
            checked((int)clutEntry.VramX),
            checked((int)clutEntry.VramY));
    }

    /// <summary>
    /// The sprite groups, in table order. A group whose bounds are empty or whose sprite count is zero is skipped;
    /// the others keep their table index.
    /// </summary>
    public static IReadOnlyList<TitleBSpriteGroup> ReadSpriteGroups(byte[] file, IReadOnlyList<TitleBLoadEntry> entries)
    {
        if (file.Length < 8)
            return Array.Empty<TitleBSpriteGroup>();

        int groupTableOffset = checked((int)BitConverter.ToUInt32(file, 0x00));
        if (groupTableOffset <= 0 || groupTableOffset + 4 > file.Length)
            return Array.Empty<TitleBSpriteGroup>();

        int minDataOffset = file.Length;
        foreach (TitleBLoadEntry entry in entries)
        {
            int dataOffset = checked((int)entry.DataOffset);
            if (dataOffset > groupTableOffset && dataOffset < minDataOffset)
                minDataOffset = dataOffset;
        }

        int maxGroupCount = Math.Max(0, (minDataOffset - groupTableOffset) / 4);
        if (maxGroupCount <= 0)
            return Array.Empty<TitleBSpriteGroup>();

        var groupOffsets = new List<int>(maxGroupCount);
        for (int i = 0; i < maxGroupCount; i++)
        {
            int offset = checked((int)BitConverter.ToUInt32(file, groupTableOffset + i * 4));
            if (offset < 0 || offset + 4 > groupTableOffset)
                break;

            groupOffsets.Add(offset);
        }

        var groups = new List<TitleBSpriteGroup>(groupOffsets.Count);
        for (int groupIndex = 0; groupIndex < groupOffsets.Count; groupIndex++)
        {
            int groupOffset = groupOffsets[groupIndex];
            int groupBoundary = groupIndex + 1 < groupOffsets.Count ? groupOffsets[groupIndex + 1] : groupTableOffset;
            if (groupBoundary <= groupOffset + 4)
                continue;

            int rawSpriteCount = checked((int)BitConverter.ToUInt32(file, groupOffset));
            int maxSpriteCount = Math.Max(0, (groupBoundary - groupOffset - 4) / SpriteSize);
            int spriteCount = Math.Min(rawSpriteCount, maxSpriteCount);
            if (spriteCount <= 0)
                continue;

            var sprites = new TitleBSprite[spriteCount];
            for (int spriteIndex = 0; spriteIndex < spriteCount; spriteIndex++)
                sprites[spriteIndex] = ReadSprite(file, groupOffset + 4 + spriteIndex * SpriteSize);

            groups.Add(new TitleBSpriteGroup(groupIndex, sprites));
        }

        return groups;
    }

    /// <summary>
    /// Finds the atlas holding the sprite's pixels: same pixel mode and CLUT position, and its texture page and UV
    /// inside the atlas. False for a 16bpp sprite, an empty sprite, or no matching atlas.
    /// </summary>
    public static bool TryResolveSprite(TitleBSprite sprite, IReadOnlyList<TitleBAtlas> atlases, out TitleBSpriteSource source)
    {
        source = default;

        PsxImageDecoder.PsxPixelMode? pixelMode = sprite.ColorMode switch
        {
            0 => PsxImageDecoder.PsxPixelMode.Bpp4,
            1 => PsxImageDecoder.PsxPixelMode.Bpp8,
            _ => null
        };

        if (pixelMode is null || sprite.Width == 0 || sprite.Height == 0)
            return false;

        int pagePixelWidth = pixelMode == PsxImageDecoder.PsxPixelMode.Bpp8 ? 128 : 256;

        foreach (TitleBAtlas atlas in atlases)
        {
            if (atlas.PixelMode != pixelMode.Value)
                continue;

            if (atlas.ClutVramX != sprite.ClutVramX || atlas.ClutVramY != sprite.ClutVramY)
                continue;

            int sourceX = sprite.TPageX * pagePixelWidth + sprite.U - atlas.PixelX;
            int sourceY = sprite.TPageY * 256 + sprite.V - atlas.VramY;
            if (sourceX < 0 || sourceY < 0)
                continue;

            if (sourceX >= atlas.Image.Width || sourceY >= atlas.Image.Height)
                continue;

            source = new TitleBSpriteSource(atlas, sourceX, sourceY);
            return true;
        }

        return false;
    }

    private static TitleBSprite ReadSprite(byte[] file, int offset)
    {
        return new TitleBSprite(
            file[offset + 0],
            file[offset + 1],
            file[offset + 2],
            file[offset + 3],
            BitConverter.ToUInt16(file, offset + 4),
            BitConverter.ToUInt16(file, offset + 6),
            BitConverter.ToUInt16(file, offset + 8),
            BitConverter.ToUInt16(file, offset + 10),
            BitConverter.ToUInt16(file, offset + 12),
            BitConverter.ToUInt16(file, offset + 14),
            BitConverter.ToUInt16(file, offset + 16),
            BitConverter.ToUInt16(file, offset + 18));
    }

    private static PsxImageDecoder.PsxClut ReadClut(byte[] file, TitleBLoadEntry entry)
    {
        int colorCount = checked((int)(entry.WidthWords * entry.Height));
        int offset = checked((int)entry.DataOffset);
        int byteCount = checked(colorCount * 2);

        if (offset < 0 || byteCount < 0 || offset > file.Length - byteCount)
            throw new InvalidDataException("TITLE.B CLUT entry is out of range.");

        ushort[] colors = BinaryReaderHelper.ReadUShortArrayFast(file, offset, colorCount);
        int colorsPerPalette = colorCount >= 256 ? 256 : 16;
        return new PsxImageDecoder.PsxClut(colors, colorsPerPalette);
    }

    private static byte[] ReadImageData(byte[] file, TitleBLoadEntry entry)
    {
        int offset = checked((int)entry.DataOffset);
        if (offset < 0 || offset >= file.Length)
            throw new InvalidDataException("TITLE.B image entry is out of range.");

        if (entry.IsCompressed)
        {
            byte[] compressed = new byte[file.Length - offset];
            Array.Copy(file, offset, compressed, 0, compressed.Length);
            return LzssDecompressor.Decompress(compressed);
        }

        int byteCount = entry.ByteCount;
        if (byteCount < 0 || offset > file.Length - byteCount)
            throw new InvalidDataException("TITLE.B raw image entry is out of range.");

        byte[] imageData = new byte[byteCount];
        Array.Copy(file, offset, imageData, 0, byteCount);
        return imageData;
    }
}
