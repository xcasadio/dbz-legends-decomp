using System.Buffers.Binary;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>A battle effect of VS.EXE to convert.</summary>
/// <param name="Name">The converter's name for the effect.</param>
/// <param name="Number">Its number in the table of the animation streams of the game.</param>
/// <param name="View">For an effect drawn by view of the camera, the view: 0 from the front, 2 from the side.</param>
/// <param name="Pictures">The picture shown at each step, by place in the sequence of the game.</param>
/// <param name="Loop">The pictures shown after them, over and over; empty when the effect ends.</param>
/// <param name="Stream">The whole stream. It is the proof of <paramref name="Pictures"/> and <paramref name="Loop"/>, so it is
/// checked in full.</param>
public sealed record BattleEffectDefinition(string Name, int Number, int View, int[] Pictures, int[] Loop, string Stream);

/// <summary>One part of a picture: a rectangle of a page, at a place around the origin of the effect, y down.</summary>
/// <param name="Palette">One of the five palettes of EFF_AUTO.B.</param>
public readonly record struct BattleEffectPart(SpriteGroupPart Sprite, int Palette)
{
    public int Page => Sprite.TexturePage & 0x1F;

    /// <summary>How the colours marked translucent are mixed: 0 half and half, 1 added.</summary>
    public int Mix => Sprite.TexturePage >> 5 & 3;
}

/// <summary>An effect with the pictures of its sequence.</summary>
/// <param name="Sequence">The parts of each picture of the sequence, in the order of the game: the first one is on top.</param>
public sealed record BattleEffect(BattleEffectDefinition Definition, IReadOnlyList<IReadOnlyList<BattleEffectPart>> Sequence)
{
    public string Name => Definition.Name;

    // SelectSpriteFrame and AdvanceSpriteFrame (0x800554E8, 0x8005574C) run in the same step when their windows both start at
    // step 1: several effects then never show the first picture of their sequence.
    public static readonly IReadOnlyList<BattleEffectDefinition> Definitions =
    [
        new("hit", 0, 0, [0, 1, 2], [], "010001001A0200080300000014FC0780E8F807809CF8078000000000000000000200030002030000FFFF0300"),
        new("guarded-hit", 2, 0, [0, 1, 2], [], "010001001A0200080500000014FC0780E8F807809CF8078000000000000000000200030002030000FFFF0300"),
        new(BlastFront, 3, 0, [1], [2, 3, 4, 5], BlastStream),
        new(BlastSide, 3, 2, [1], [2, 3, 4, 5], BlastStream),
        // The last picture has a delay of one step more.
        new(ChargeFlame, 4, 0, [1, 2, 3, 4, 5], [6, 7, 8, 8],
            "010001001A0200080700000014FC0780E8F807809CF807800000000000000000010014000603000108060000140014000E050000130000000000041902800000FFFF1400"),
        new("attack-smoke", 5, 0, [0, 1, 2, 3, 4, 5, 6], [], "010001001A0200080001000014FC0780E8F807809CF8078000000000000000000200070002030000FFFF0700"),
        new("launch-smoke", 6, 0, [0, 1, 2, 3, 4, 5, 6], [], "010001001A0200080100000014FC0780E8F807809CF8078000000000000000000200070002030000FFFF0700"),
        new("charge-spark-1", 7, 0, [1, 2, 2], [], "010001001A0200080800000014FC0780E8F807809CF807800000000000000000010002000603000104000000FFFF0300"),
        new("charge-spark-2", 8, 0, [1, 1, 1], [], "010001001A020008090C000014FC0780E8F807809CF8078000000000000000000100030002030000FFFF0300"),
        new("charge-spark-3", 9, 0, [1, 1], [], "010001001A0200080A0D000014FC0780E8F807809CF8078000000000000000000100020002030000FFFF0200"),
        new("charge-spark-4", 10, 0, [1, 1], [], "010001001A0200080B0E000014FC0780E8F807809CF8078000000000000000000100020002030000FFFF0200"),
        new("charge-spark-5", 11, 0, [1, 1], [], "010001001A0200080C0F000014FC0780E8F807809CF8078000000000000000000100020002030000FFFF0200"),
        new(HeavyHit, 12, 0, [0, 1, 2, 3, 4], [], "010001001A0200080600000014FC0780E8F807809CF8078000000000000000000200050002030000FFFF0500"),
        // The stream chooses the sequence of the view again at each step, which shows its first picture once the last one is over.
        new("dust", 14, 0, [1, 2, 3, 0, 0, 0], [], DustStream),
        new(SideDust, 14, 2, [1, 2, 3, 0, 0, 0], [], DustStream),
        new("blast-impact", 15, 0, [0, 1, 2, 3, 4, 5, 6], [], "010001001A0200080D00000014FC0780E8F807809CF8078000000000000000000200070002030000FFFF0700"),
        new("combo-hit", 17, 0, [0, 1, 2, 3], [], "010001001A0200080F10000014FC0780E8F807809CF8078000000000000000000200040002030000FFFF0400"),
        new("speed-lines", 18, 0, [0, 0, 0, 0], [], "010001001A0200081011000014FC0780E8F807809CF807800000000000000000FFFF0400"),
        // Until the attack leaves; the last picture of the sequence follows.
        new(HandGlow, 19, 0, [], [1, 2, 0],
            "010001001A0200081112000014FC0780E8F807809CF807800000000000000000010004000E05020B000002000000001D02800000010003000603000102000000" +
            "010003000A060C000000000005000000010003000E050000020000000000401D02800000010004000E05020B040004000000401D028000000100030002030000" +
            "010003000A060C000000000005000000010003000E050000020000000000401D02800000FFFF0400"),
    ];

    public const string BlastFront = "ki-blast-front", BlastSide = "ki-blast-side";
    public const string ChargeFlame = "charge-flame", HandGlow = "hand-glow";
    public const string HeavyHit = "heavy-hit", SideDust = "side-dust";

    private const string BlastStream =
        "010001001A0200080000000070FC0780E8F807809CF807800000000094F807800100010002120800010028000602000505000000010028000603000105020000" +
        "010001000A040203000000000A000E00010028000E08040001030708020901075E000000010028000E050104000000000080A81A02800000" +
        "010028000E08040001030708020901803E000000020028000A040203000000000A000E00020028000600030103030400FFFF2800";

    private const string DustStream =
        "010001001A020008000100005CFC0780E8F807809CF8078000000000000000000100060006020005050100000100060002030000FFFF0600";

    // One pointer per effect. A stream starts with a record of 6 + 26 bytes, which chooses a sequence.
    private const uint StreamTableAddress = 0x800217F0;
    private const int SequenceOffset = 8, SequenceTableOffset = 12, GroupTableOffset = 16;

    // The palettes are at (n x 16, 480) in video memory.
    private const int PaletteRow = 0x1E0;

    /// <summary>Reads the pictures of every effect of <see cref="Definitions"/>.</summary>
    /// <exception cref="InvalidDataException">VS.EXE is not the expected one; the message names the effect and the address.</exception>
    public static IReadOnlyList<BattleEffect> ReadAll(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        return Definitions.Select(definition => Read(vsExePath, executable, definition)).ToArray();
    }

    private static BattleEffect Read(string vsExePath, PsxExecutable executable, BattleEffectDefinition definition)
    {
        string name = $"effect {definition.Number} ({definition.Name})";
        uint streamAddress = executable.ReadWords(name, StreamTableAddress + (uint)definition.Number * sizeof(uint), 1)[0];
        byte[] expected = Convert.FromHexString(definition.Stream);
        ReadOnlySpan<byte> stream = executable.ReadBytes(name, streamAddress, expected.Length);
        int difference = stream.CommonPrefixLength(expected);
        if (difference < expected.Length)
            throw new InvalidDataException(
                $"'{vsExePath}': '{name}' at 0x{streamAddress + difference:X8} holds 0x{stream[difference]:X2}, expected 0x{expected[difference]:X2}.");

        uint Pointer(uint table, int index) => executable.ReadWords(name, table + (uint)index * sizeof(uint), 1)[0];
        uint sequenceTable = BinaryPrimitives.ReadUInt32LittleEndian(stream[SequenceTableOffset..]);
        uint groupTable = BinaryPrimitives.ReadUInt32LittleEndian(stream[GroupTableOffset..]);
        uint sequence = Pointer(sequenceTable, stream[SequenceOffset] + definition.View);

        // The number of pictures, then three bytes per picture: the first one is the group.
        int count = executable.ReadBytes(name, sequence, 1)[0];
        if (definition.Pictures.Concat(definition.Loop).Max() >= count)
            throw new InvalidDataException($"'{vsExePath}': '{name}' has {count} pictures at 0x{sequence:X8}, not enough.");

        ReadOnlySpan<byte> pictures = executable.ReadBytes(name, sequence + 1, count * 3);
        var groups = new IReadOnlyList<BattleEffectPart>[count];
        for (int i = 0; i < count; i++)
            groups[i] = ReadGroup(vsExePath, executable, name, Pointer(groupTable, pictures[i * 3]));
        return new BattleEffect(definition, groups);
    }

    private static BattleEffectPart[] ReadGroup(string vsExePath, PsxExecutable executable, string name, uint address)
    {
        const int countSize = sizeof(uint), codedSize = 16, explicitSize = 20, maximumParts = 16;
        uint count = executable.ReadWords(name, address, 1)[0];
        if (count is 0 or > maximumParts)
            throw new InvalidDataException($"'{vsExePath}': '{name}' has a picture of {count} parts at 0x{address:X8}.");

        var parts = new BattleEffectPart[count];
        for (int i = 0; i < parts.Length; i++)
        {
            // SpriteGroupPart reads the count of the group before its first part: here, the four bytes before any part.
            ReadOnlySpan<byte> bytes = executable.ReadBytes(name, address, SpriteGroupPart.ByteCount);
            SpriteGroupPart sprite = SpriteGroupPart.Read(bytes);
            int palette = BinaryPrimitives.ReadUInt16LittleEndian(bytes[(countSize + 4)..]);
            int size = BinaryPrimitives.ReadUInt16LittleEndian(bytes[(countSize + 6)..]) >> 9 & 0x78;
            parts[i] = new BattleEffectPart(sprite, palette & 0x3F);
            if (palette >> 6 != PaletteRow || parts[i].Palette >= EffectPictureLoader.PaletteCount
                || parts[i].Page is not (EffectPictureLoader.TexturePage or EffectPictureLoader.SecondTexturePage))
                throw new InvalidDataException(
                    $"'{vsExePath}': '{name}' has a part with the palette 0x{palette:X4} and the page 0x{sprite.TexturePage:X3} at 0x{address:X8}, not of EFF_AUTO.B.");

            address += (uint)(size == 0 ? explicitSize : codedSize);
        }

        return parts;
    }
}
