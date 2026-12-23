using System.Buffers.Binary;

namespace PsxTools;

/// <summary>The pictures of the screen after a VS battle. A group gives a part of the letters and its place on the screen.</summary>
/// <param name="Background">The whole screen.</param>
/// <param name="Letters">The sheet of the four words.</param>
/// <param name="Player1">"1P".</param>
/// <param name="Player2">"2P".</param>
/// <param name="Com">"COM".</param>
/// <param name="Win">"WIN".</param>
public sealed record ResultScreenPictures(
    PsxImageDecoder.RgbaImage Background, PsxImageDecoder.RgbaImage Letters,
    SpriteGroupPart Player1, SpriteGroupPart Player2, SpriteGroupPart Com, SpriteGroupPart Win);

/// <summary>
/// Reads SUB\VSEXT.B, which VS.EXE loads after a battle (RunSubScreenTransitionTask @ 0x80029200): the offset of a table of
/// six sprite groups, the offset of a table of images with the layout of the arena files, then both tables and their data
/// (docs/VS_SELECT_STUDY.md, 7).
/// </summary>
public static class ResultScreenLoader
{
    public const int ScreenWidth = 320, ScreenHeight = 240;
    public const int LettersWidth = 256, LettersHeight = 96;

    private const int GroupCount = 6;

    private static readonly (uint X, uint Y) BackgroundImage = (320, 0), BackgroundClut = (0, 480);
    private static readonly (uint X, uint Y) LettersImage = (512, 0), LettersClut = (0, 481);

    // The texture page of the letters: x 512, y 0, 4 bits.
    private const int LettersPage = 8;

    /// <exception cref="InvalidDataException">The file does not have this layout; the message names <paramref name="fileName"/>.</exception>
    public static ResultScreenPictures Load(byte[] file, string fileName)
    {
        ArgumentNullException.ThrowIfNull(file);

        int groups = Offset(file, fileName, 0);
        IReadOnlyList<StgTxRecord> records = StgTxLoader.ReadRecords(file, fileName, Offset(file, fileName, sizeof(uint)));

        // Groups 0 and 1 are the two halves of the background.
        SpriteGroupPart Word(int index)
        {
            int offset = Offset(file, fileName, groups + index * sizeof(uint));
            if (offset > file.Length - SpriteGroupPart.ByteCount)
                throw new InvalidDataException($"'{fileName}': sprite group {index} at 0x{offset:X} is outside the file (0x{file.Length:X} bytes).");

            SpriteGroupPart group = SpriteGroupPart.Read(file.AsSpan(offset));
            if (!group.IsPlain || group.TexturePage != LettersPage || group.U + group.Width > LettersWidth || group.V + group.Height > LettersHeight
                || group.LocalX + group.Width > ScreenWidth || group.LocalY + group.Height > ScreenHeight)
                throw new InvalidDataException($"'{fileName}': sprite group {index} is not a word of the {LettersWidth}x{LettersHeight} letters: {group}.");
            return group;
        }

        if (groups > file.Length - GroupCount * sizeof(uint))
            throw new InvalidDataException($"'{fileName}': the table of sprite groups at 0x{groups:X} is outside the file (0x{file.Length:X} bytes).");

        return new ResultScreenPictures(
            StgTxLoader.Decode(file, records, fileName, BackgroundImage, BackgroundClut, PsxImageDecoder.PsxPixelMode.Bpp8, ScreenWidth, ScreenHeight),
            StgTxLoader.Decode(file, records, fileName, LettersImage, LettersClut, PsxImageDecoder.PsxPixelMode.Bpp4, LettersWidth, LettersHeight),
            Word(2), Word(3), Word(4), Word(5));
    }

    private static int Offset(byte[] file, string fileName, int at)
    {
        if (at > file.Length - sizeof(uint))
            throw new InvalidDataException($"'{fileName}': no offset at 0x{at:X}, the file has 0x{file.Length:X} bytes.");
        uint offset = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(at));
        if (offset >= file.Length)
            throw new InvalidDataException($"'{fileName}': the offset 0x{offset:X} at 0x{at:X} is outside the file (0x{file.Length:X} bytes).");
        return (int)offset;
    }
}
