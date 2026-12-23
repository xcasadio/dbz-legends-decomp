using System.Runtime.CompilerServices;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The battle arena's values, read from VS.EXE. The addresses were read in the raw instructions of the file on
/// 2026-12-23 (openspec/changes/add-battle-arena-conversion, task 1.1). Lengths are the game's world units.
/// </summary>
public sealed class VsExeConstants
{
    public const int ArenaCount = 8;

    /// <summary>One turn in the game's angle unit (rsin and rcos tables of 4096 entries).</summary>
    public const int AngleUnitsPerTurn = 4096;

    // InitBattleStageAssets @ 0x800414EC reads three words (R, G, B) per arena at 0x800415CC.
    private const uint BackgroundColorsAddress = 0x80082C30;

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
    };

    private readonly IReadOnlyDictionary<string, int> _values;

    private VsExeConstants(IReadOnlyDictionary<string, int> values, IReadOnlyList<ArenaColor> backgroundColors)
    {
        _values = values;
        BackgroundColors = backgroundColors;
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

    /// <summary>The background colour of each arena, by arena number minus one, as stored: 8 bits per component.</summary>
    public IReadOnlyList<ArenaColor> BackgroundColors { get; }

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

        return new VsExeConstants(values, colors);
    }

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
        // Whole strips in half a turn: the backdrop closes without a seam.
        if (AngleUnitsPerTurn / 2 % (values[nameof(BackdropScrollMask)] + 1) != 0 || values[nameof(BackdropPanelCount)] % 2 != 0)
            throw new InvalidDataException($"'{vsExePath}': '{nameof(BackdropScrollMask)}' or '{nameof(BackdropPanelCount)}' does not close the backdrop.");

        void CheckValue(string name, int expected)
        {
            if (values[name] != expected)
                throw new InvalidDataException($"'{vsExePath}': '{name}' is {values[name]}, expected {expected} for the pictures.");
        }
    }

    private int Value([CallerMemberName] string name = "") => _values[name];
}

/// <summary>A display colour, 8 bits per component.</summary>
public readonly record struct ArenaColor(byte R, byte G, byte B);
