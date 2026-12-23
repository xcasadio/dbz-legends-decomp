using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The values of the battle arenas and of the fighter sprites, read from VS.EXE. The addresses were read in the raw
/// instructions of the file on 2026-12-23 (openspec/changes/add-battle-arena-conversion and
/// add-fighter-sprite-conversion, task 1.1 of each). Lengths are the game's world units.
/// </summary>
public sealed class VsExeConstants
{
    public const int ArenaCount = 8;

    /// <summary>One turn in the game's angle unit (rsin and rcos tables of 4096 entries).</summary>
    public const int AngleUnitsPerTurn = 4096;

    // InitBattleStageAssets @ 0x800414EC reads three words (R, G, B) per arena at 0x800415CC.
    private const uint BackgroundColorsAddress = 0x80082C30;

    // FUN_80045AF0 reads one 16-bit value per 1/16 of a turn: the view, and 0x80 when it is mirrored.
    private const uint ViewsAddress = 0x80082E24;
    private const int ViewSectorCount = 16;
    private const int MirrorFlag = 0x80;

    // LoadFighterArchiveForSlot @ 0x80026D08 reads 0x8008330E + 0x12 * number, from number 1.
    private const uint FighterFilesAddress = 0x8008330E + FighterFileNameSize;
    private const int FighterFileNameSize = 0x12;
    private const int FighterCount = 38;

    // DrawFighterShadow @ 0x80047A24.
    private const uint ShadowGroupAddress = 0x8007F7B8;

    /// <summary>The animation stream 0, the same for every fighter: the idle state.</summary>
    public const uint IdleStreamAddress = 0x80102078;

    // Each operation: first and last step, payload size and operation, payload (StepAnimStream @ 0x800539D0).
    // Operation 2 chooses a sequence and a delay row, 3 plays the frames 0 to n in a loop, 5 branches; 0xFFFF ends the list
    // and gives the length of the loop in steps.
    private static readonly byte[] IdleStream = Convert.FromHexString(string.Concat(
        "01000800", "0601", "000201040700",
        "01000100", "0602", "030000030000",
        "01000800", "0A06", "09000000000000000000",
        // In the air (the height is not 0): go to 0x801020C4.
        "01000800", "0E05", "010000000000FFFFC42010800000",
        "01000800", "0603", "030101000000",
        "FFFF0800",
        // 0x801020C4.
        "01000100", "0602", "030001010000",
        "01000800", "0603", "030103000000",
        "FFFF0800"));

    private const int GroundSelect = 0x10, GroundEnd = 0x48, AirSelect = 0x50, AirEnd = 0x64;

    // main @ 0x80062134 (display height: the height of the draw environments), RunBattleCameraTask @ 0x80027670, InitBattleStageAssets @ 0x800414EC,
    // DrawStageGroundGrid @ 0x80041724, InitializeStageBackdropStrip @ 0x80041AA8, DrawStageBackdropStrip @ 0x80041D20.
    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // SetupGeometry(160, 239, 512, ...): the projection centre and distance.
        new ExeConstant(nameof(ProjectionCenterX), 0x800621E8, 0x3404, "ori a0,zero,0xa0"),
        new ExeConstant(nameof(ProjectionCenterY), 0x800621EC, 0x3405, "ori a1,zero,0xef"),
        new ExeConstant(nameof(ProjectionDistance), 0x800621F0, 0x3406, "ori a2,zero,0x200"),
        new ExeConstant(nameof(DisplayHeight), 0x8006229C, 0x3414, "ori s4,zero,0xf0"),
        // The size given to 0x8007EC90, which prepares the draw environments.
        new ExeConstant(nameof(DisplayWidth), 0x80062488, 0x3407, "ori a3,zero,0x140"),
        // The opening shot.
        new ExeConstant(nameof(CameraTargetHeight), 0x800278F8, 0x3402, "ori v0,zero,0x160"),
        new ExeConstant(nameof(CameraPitch), 0x8002790C, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant(nameof(CameraDistance), 0x8002791C, 0x3402, "ori v0,zero,0x620"),
        new ExeConstant(nameof(CameraYawStep), 0x80027958, 0x2442, "addiu v0,v0,0x6"),
        // The ground: cells of 0x100 units, whose texture coordinates go from 0 to 0x1f included.
        new ExeConstant(nameof(GroundCellSize), 0x8004160C, 0x3414, "ori s4,zero,0x100"),
        new ExeConstant(nameof(GroundCellLastTexel), 0x8004165C, 0x3402, "ori v0,zero,0x1f"),
        new ExeConstant(nameof(GroundEdge), 0x800417E8, 0x2442, "addiu v0,v0,-0xc00"),
        // The ground brightness: 0xff - ((0x800 - depth / 4) >> 4).
        new ExeConstant(nameof(GroundShadeDepthBase), 0x80041888, 0x3403, "ori v1,zero,0x800"),
        new ExeConstant(nameof(GroundShadeMax), 0x80041960, 0x3402, "ori v0,zero,0xff"),
        // The backdrop strip: 8 panels of 0x80, from y = -0x7c to 4 (y points down), scaled by 0x7000 / 0x1000.
        new ExeConstant(nameof(BackdropPanelWidth), 0x80041BD4, 0x2694, "addiu s4,s4,0x80"),
        new ExeConstant(nameof(BackdropPanelCount), 0x80041CCC, 0x2AA2, "slti v0,s5,0x8"),
        new ExeConstant(nameof(BackdropTop), 0x80041BD8, 0x2406, "addiu a2,zero,-0x7c"),
        new ExeConstant(nameof(BackdropBottom), 0x80041AD0, 0x341E, "ori s8,zero,0x4"),
        new ExeConstant(nameof(BackdropDistance), 0x80041AC8, 0x3416, "ori s6,zero,0x9d8"),
        new ExeConstant(nameof(BackdropScale), 0x80041B18, 0x3402, "ori v0,zero,0x7000"),
        new ExeConstant(nameof(BackdropLastTexel), 0x80041CB4, 0x3402, "ori v0,zero,0x7f"),
        // The strip scrolls by one unit for two angle units, and wraps after this mask.
        new ExeConstant(nameof(BackdropScrollMask), 0x80041E34, 0x3063, "andi v1,v1,0x3ff"),
        // The main loop: VSync(3), the delay slot of jal VSync @ 0x80062470.
        new ExeConstant(nameof(FrameVSyncInterval), 0x80062474, 0x3404, "ori a0,zero,0x3"),
        // DrawFighterSprite @ 0x800477EC: what is added to the scale of a fighter group, 0x1000 for 1.
        new ExeConstant(nameof(FighterScaleXBias), 0x800478C4, 0x3402, "ori v0,zero,0x249"),
        new ExeConstant(nameof(FighterScaleYBias), 0x800478CC, 0x3402, "ori v0,zero,0x249"),
        // DrawFighterShadow @ 0x80047A24: the same for the shadow group, and its CLUT.
        new ExeConstant(nameof(ShadowScaleXBias), 0x80047A94, 0x3404, "ori a0,zero,0x800"),
        new ExeConstant(nameof(ShadowScaleYBias), 0x80047A9C, 0x3404, "ori a0,zero,0x800"),
        new ExeConstant(nameof(ShadowClut), 0x80047AAC, 0x3404, "ori a0,zero,0x7d00"),
        // main writes this colour, black with the translucency bit, in the colours 1 to 255 of the CLUT at row 0x1f4.
        new ExeConstant(nameof(ShadowColor), 0x8006224C, 0x3404, "ori a0,zero,0x8000"),
        new ExeConstant(nameof(ShadowClutRow), 0x80062278, 0x3406, "ori a2,zero,0x1f4"),
    };

    private readonly IReadOnlyDictionary<string, int> _values;

    private VsExeConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
    }

    public int ProjectionCenterX => Value();
    public int ProjectionCenterY => Value();
    public int ProjectionDistance => Value();
    public int DisplayWidth => Value();
    public int DisplayHeight => Value();
    public int CameraTargetHeight => Value();
    public int CameraPitch => Value();
    public int CameraDistance => Value();
    public int CameraYawStep => Value();
    public int GroundCellSize => Value();
    public int GroundCellLastTexel => Value();
    public int GroundEdge => Value();
    public int GroundShadeDepthBase => Value();
    public int GroundShadeMax => Value();
    public int BackdropPanelWidth => Value();
    public int BackdropPanelCount => Value();
    public int BackdropTop => Value();
    public int BackdropBottom => Value();
    public int BackdropDistance => Value();
    public int BackdropScale => Value();
    public int BackdropLastTexel => Value();
    public int BackdropScrollMask => Value();
    public int FrameVSyncInterval => Value();
    public int FighterScaleXBias => Value();
    public int FighterScaleYBias => Value();
    public int ShadowScaleXBias => Value();
    public int ShadowScaleYBias => Value();
    public int ShadowClut => Value();
    public int ShadowColor => Value();
    public int ShadowClutRow => Value();

    /// <summary>The background colour of each arena, by arena number minus one, as stored: 8 bits per component.</summary>
    public IReadOnlyList<ArenaColor> BackgroundColors { get; private init; } = [];

    /// <summary>The view for each 1/16 of a turn of the camera plus the fighter, from the back.</summary>
    public IReadOnlyList<FighterView> FighterViews { get; private init; } = [];

    /// <summary>The archive of each fighter, by fighter number minus one, relative to the disc: some serve twice.</summary>
    public IReadOnlyList<string> FighterFiles { get; private init; } = [];

    public FighterIdle IdleOnGround { get; private init; }
    public FighterIdle IdleInAir { get; private init; }

    /// <summary>Where the shadow picture is, and its size.</summary>
    public SpriteGroupPart ShadowGroup { get; private init; }

    /// <summary>World units per pixel of a fighter sprite.</summary>
    public float FighterUnitsPerPixel => Scale(FighterScaleXBias);

    /// <summary>World units per pixel of the shadow.</summary>
    public float ShadowUnitsPerPixel => Scale(ShadowScaleXBias);

    /// <summary>The target rate of the battle loop: one step every <see cref="FrameVSyncInterval"/> vertical blanks.</summary>
    public double FramesPerSecond => TitleExeConstants.NtscNonInterlacedRefreshHz / FrameVSyncInterval;

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not the expected executable; the message names the constant,
    /// its address, the expected and the found bytes.</exception>
    public static VsExeConstants Read(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        IReadOnlyDictionary<string, int> values = executable.ReadConstants(Table);
        CheckSizes(vsExePath, values);

        uint[] words = executable.ReadWords(nameof(BackgroundColors), BackgroundColorsAddress, ArenaCount * 3);
        var colors = new ArenaColor[ArenaCount];
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i] > byte.MaxValue)
                throw new InvalidDataException(
                    $"'{vsExePath}': '{nameof(BackgroundColors)}' at 0x{BackgroundColorsAddress + i * sizeof(uint):X8} holds {words[i]}, not a colour component.");
        }

        for (int i = 0; i < colors.Length; i++)
            colors[i] = new ArenaColor((byte)words[i * 3], (byte)words[i * 3 + 1], (byte)words[i * 3 + 2]);

        return new VsExeConstants(values)
        {
            BackgroundColors = colors,
            FighterViews = ReadViews(vsExePath, executable),
            FighterFiles = ReadFighterFiles(vsExePath, executable),
            IdleOnGround = ReadIdle(vsExePath, executable, GroundSelect, GroundEnd),
            IdleInAir = ReadIdle(vsExePath, executable, AirSelect, AirEnd),
            ShadowGroup = ReadShadowGroup(vsExePath, executable),
        };
    }

    private static FighterView[] ReadViews(string vsExePath, PsxExecutable executable)
    {
        ReadOnlySpan<byte> bytes = executable.ReadBytes(nameof(FighterViews), ViewsAddress, ViewSectorCount * sizeof(ushort));
        var views = new FighterView[ViewSectorCount];
        for (int i = 0; i < views.Length; i++)
        {
            int value = BinaryPrimitives.ReadUInt16LittleEndian(bytes[(i * sizeof(ushort))..]);
            views[i] = new FighterView(value & ~MirrorFlag, (value & MirrorFlag) != 0);
            if (views[i].View >= FighterArchiveLoader.ViewCount)
                throw new InvalidDataException($"'{vsExePath}': '{nameof(FighterViews)}' at 0x{ViewsAddress + i * sizeof(ushort):X8} holds 0x{value:X}, not a view.");
        }

        return views;
    }

    /// <summary>The names are \AT1\XXX.B;1 or \AT2\XXX.B;1, padded with zeros.</summary>
    private static string[] ReadFighterFiles(string vsExePath, PsxExecutable executable)
    {
        ReadOnlySpan<byte> bytes = executable.ReadBytes(nameof(FighterFiles), FighterFilesAddress, FighterCount * FighterFileNameSize);
        var files = new string[FighterCount];
        for (int i = 0; i < files.Length; i++)
        {
            string name = Encoding.ASCII.GetString(bytes.Slice(i * FighterFileNameSize, FighterFileNameSize)).TrimEnd('\0');
            Match match = Regex.Match(name, @"^\\(AT[12])\\([A-Z0-9]+\.B);1$");
            if (!match.Success)
                throw new InvalidDataException($"'{vsExePath}': '{nameof(FighterFiles)}' at 0x{FighterFilesAddress + i * FighterFileNameSize:X8} is not the name of a fighter archive.");
            files[i] = Path.Combine(match.Groups[1].Value, match.Groups[2].Value);
        }

        return files;
    }

    private static FighterIdle ReadIdle(string vsExePath, PsxExecutable executable, int select, int end)
    {
        ReadOnlySpan<byte> stream = executable.ReadBytes("IdleStream", IdleStreamAddress, IdleStream.Length);
        int difference = stream.CommonPrefixLength(IdleStream);
        if (difference < IdleStream.Length)
            throw new InvalidDataException(
                $"'{vsExePath}': 'IdleStream' at 0x{IdleStreamAddress + difference:X8} holds 0x{stream[difference]:X2}, expected 0x{IdleStream[difference]:X2}.");

        // The payload of operation 2: binding, flags, sequence, delay row.
        return new FighterIdle(stream[select + 4], stream[select + 5], BinaryPrimitives.ReadUInt16LittleEndian(stream[(end + 2)..]));
    }

    private static SpriteGroupPart ReadShadowGroup(string vsExePath, PsxExecutable executable)
    {
        SpriteGroupPart part = SpriteGroupPart.Read(executable.ReadBytes(nameof(ShadowGroup), ShadowGroupAddress, SpriteGroupPart.ByteCount));
        if (!part.IsPlain || part.TexturePage != EffectPictureLoader.TexturePage)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(ShadowGroup)}' at 0x{ShadowGroupAddress:X8} is not one plain part of the effect picture: {part}.");

        return part;
    }

    private static float Scale(int bias) => (SpriteGroupPart.NoScale + bias) / (float)SpriteGroupPart.NoScale;

    /// <summary>
    /// The instructions are checked by their upper half only: a size or a count that is not positive would fail in the
    /// middle of the writing.
    /// </summary>
    private static void CheckSizes(string vsExePath, IReadOnlyDictionary<string, int> values)
    {
        string[] sizes =
        [
            nameof(ProjectionDistance), nameof(DisplayWidth), nameof(DisplayHeight), nameof(CameraDistance), nameof(CameraYawStep),
            nameof(GroundCellSize), nameof(GroundShadeDepthBase), nameof(BackdropPanelWidth), nameof(BackdropPanelCount),
            nameof(BackdropDistance), nameof(BackdropScale), nameof(FrameVSyncInterval),
        ];
        foreach (string name in sizes)
        {
            if (values[name] <= 0)
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {values[name]}, not a size.");
        }

        // The pictures of STGxTX.B have fixed sizes, which the last texel of each quad must match.
        CheckValue(nameof(GroundCellLastTexel), StgTxLoader.GroundSize / 2 - 1);
        CheckValue(nameof(BackdropLastTexel), StgTxLoader.BackdropViewSize - 1);
        // Square pixels, and a shadow of black at 50 %.
        CheckValue(nameof(FighterScaleYBias), values[nameof(FighterScaleXBias)]);
        CheckValue(nameof(ShadowScaleYBias), values[nameof(ShadowScaleXBias)]);
        CheckValue(nameof(ShadowColor), 0x8000);
        CheckValue(nameof(ShadowClut), values[nameof(ShadowClutRow)] * 64);
        // Whole strips in half a turn: the backdrop closes without a seam.
        if (AngleUnitsPerTurn / 2 % (values[nameof(BackdropScrollMask)] + 1) != 0 || values[nameof(BackdropPanelCount)] % 2 != 0)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(BackdropScrollMask)}' or '{nameof(BackdropPanelCount)}' does not close the backdrop.");

        void CheckValue(string name, int expected)
        {
            if (values[name] != expected)
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {values[name]}, expected {expected}.");
        }
    }

    private int Value([CallerMemberName] string name = "") => _values[name];
}

/// <summary>A drawn view, 0 (back) to 4 (front), and whether it is shown mirrored.</summary>
public readonly record struct FighterView(int View, bool Mirrored);

/// <summary>An idle animation: its sequence, its row in the delay table, and the length of its loop in game steps.</summary>
public readonly record struct FighterIdle(int Sequence, int DelayRow, int Steps);

/// <summary>A display colour, 8 bits per component.</summary>
public readonly record struct ArenaColor(byte R, byte G, byte B);
