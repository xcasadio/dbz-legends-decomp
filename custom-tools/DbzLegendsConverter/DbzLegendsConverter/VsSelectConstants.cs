using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The two screens of the VS mode, the choice of the mode and the choice of the teams: positions, sizes, steps and tables
/// read from SELECT.EXE, each checked against the instruction that carries it. Positions are from the centre of the screen,
/// as the game writes them. The addresses come from the disassembly of the functions named below.
/// </summary>
/// <remarks>A u or a v the table does not name is 0. See docs/VS_SELECT_STUDY.md.</remarks>
public sealed class VsSelectConstants
{
    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // FUN_8002a178 @ 0x8002A178, the choice of the mode: a picture of the fighters in two halves, a title and three rows.
        new ExeConstant("background.leftTPage", 0x8002A1C8, 0x3402, "ori v0,zero,0x15"),
        new ExeConstant("background.leftX", 0x8002A1D4, 0x2402, "addiu v0,zero,-0xa0"),
        new ExeConstant("background.y", 0x8002A1D8, 0x2406, "addiu a2,zero,-0x78"),
        new ExeConstant("background.leftWidth", 0x8002A1E4, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("background.height", 0x8002A1E8, 0x3405, "ori a1,zero,0xf0"),
        new ExeConstant("background.clutY", 0x8002A1EC, 0x3404, "ori a0,zero,0x1f2"),
        new ExeConstant("background.attributeHigh", 0x8002A1F0, 0x3C03, "lui v1,0x100"),
        new ExeConstant("background.rightTPage", 0x8002A1FC, 0x3402, "ori v0,zero,0x17"),
        new ExeConstant("background.rightX", 0x8002A208, 0x3402, "ori v0,zero,0x60"),
        new ExeConstant("background.rightWidth", 0x8002A214, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("title.tpage", 0x8002A220, 0x3402, "ori v0,zero,0xd"),
        new ExeConstant("title.x", 0x8002A22C, 0x3402, "ori v0,zero,0x8"),
        new ExeConstant("title.y", 0x8002A238, 0x2402, "addiu v0,zero,-0x4c"),
        new ExeConstant("title.width", 0x8002A244, 0x3402, "ori v0,zero,0xe0"),
        new ExeConstant("title.height", 0x8002A250, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("title.clutX", 0x8002A25C, 0x3402, "ori v0,zero,0x170"),
        new ExeConstant("title.clutY", 0x8002A268, 0x3402, "ori v0,zero,0x1fd"),
        new ExeConstant("title.pivotX", 0x8002A274, 0x3402, "ori v0,zero,0x70"),
        new ExeConstant("title.pivotY", 0x8002A280, 0x3402, "ori v0,zero,0x14"),
        // The v of a row is a byte: -0x48 is 0xb8.
        new ExeConstant("row.tpage", 0x8002A1A4, 0x340F, "ori t7,zero,0xd"),
        new ExeConstant("row.x", 0x8002A1A8, 0x340E, "ori t6,zero,0x4"),
        new ExeConstant("row.width", 0x8002A1AC, 0x340D, "ori t5,zero,0x98"),
        new ExeConstant("row.height", 0x8002A1B0, 0x340C, "ori t4,zero,0x18"),
        new ExeConstant("row.clutX", 0x8002A1B4, 0x340B, "ori t3,zero,0x170"),
        new ExeConstant("row.startLevel", 0x8002A1B8, 0x340A, "ori t2,zero,0x3c"),
        new ExeConstant("row.firstV", 0x8002A1BC, 0x2409, "addiu t1,zero,-0x48"),
        new ExeConstant("row.firstY", 0x8002A1C0, 0x2408, "addiu t0,zero,-0x14"),
        new ExeConstant("row.stepV", 0x8002A310, 0x2529, "addiu t1,t1,0x18"),
        new ExeConstant("row.stepY", 0x8002A324, 0x2508, "addiu t0,t0,0x1c"),
        new ExeConstant("row.clutY", 0x8002A328, 0x3402, "ori v0,zero,0x1fd"),
        new ExeConstant("row.pivotX", 0x8002A33C, 0x3402, "ori v0,zero,0x4c"),
        new ExeConstant("row.pivotY", 0x8002A350, 0x3402, "ori v0,zero,0xc"),
        new ExeConstant("row.count", 0x8002A3F8, 0x2A22, "slti v0,s1,0x3"),
        // How the mode menu leaves, and how the title and the rows widen past their size and come back.
        new ExeConstant("entrance.titleStep", 0x8002A424, 0x2442, "addiu v0,v0,-0x4"),
        new ExeConstant("entrance.rowStep", 0x8002A430, 0x2463, "addiu v1,v1,-0x8"),
        new ExeConstant("entrance.panelStep", 0x8002A460, 0x2463, "addiu v1,v1,0x8"),
        new ExeConstant("entrance.widenUntil", 0x8002A490, 0x2A22, "slti v0,s1,0x60"),
        new ExeConstant("entrance.widenStep", 0x8002A4A4, 0x2442, "addiu v0,v0,0x200"),
        new ExeConstant("entrance.shrinkStep", 0x8002A4B0, 0x2442, "addiu v0,v0,-0x400"),
        new ExeConstant("entrance.step", 0x8002A4E0, 0x2631, "addiu s1,s1,0x4"),
        new ExeConstant("entrance.end", 0x8002A4E4, 0x2A22, "slti v0,s1,0x80"),
        // The choice of the teams: what the two rows of places are made of.
        new ExeConstant("sheet.tpage", 0x8002A4EC, 0x3406, "ori a2,zero,0xd"),
        new ExeConstant("sheet.clutX", 0x8002A4F4, 0x3405, "ori a1,zero,0x170"),
        new ExeConstant("sheet.clutY", 0x8002A4F8, 0x3404, "ori a0,zero,0x1f9"),
        new ExeConstant("place.size", 0x8002A544, 0x3408, "ori t0,zero,0x30"),
        new ExeConstant("place.pivotY", 0x8002A548, 0x3409, "ori t1,zero,0x18"),
        new ExeConstant("panel.x", 0x8002A550, 0x3403, "ori v1,zero,0x8"),
        new ExeConstant("panel.row0Y", 0x8002A554, 0x2402, "addiu v0,zero,-0x30"),
        new ExeConstant("panel.v", 0x8002A558, 0x3406, "ori a2,zero,0x88"),
        new ExeConstant("panel.width", 0x8002A55C, 0x3405, "ori a1,zero,0x100"),
        new ExeConstant("panel.height", 0x8002A560, 0x3404, "ori a0,zero,0x30"),
        new ExeConstant("panel.pivotX", 0x8002A56C, 0x3402, "ori v0,zero,0x80"),
        new ExeConstant("plate.x", 0x8002A580, 0x2405, "addiu a1,zero,-0x78"),
        new ExeConstant("plate.row0Y", 0x8002A594, 0x2402, "addiu v0,zero,-0x28"),
        new ExeConstant("plate.width", 0x8002A5A8, 0x3404, "ori a0,zero,0x38"),
        new ExeConstant("plate.height", 0x8002A5C4, 0x3403, "ori v1,zero,0x20"),
        new ExeConstant("plate.row1Y", 0x8002A5D0, 0x3402, "ori v0,zero,0x10"),
        // A place is at ((column * 3) << 4) + left, ((row * 7) << 3) + top, with four columns to a row.
        new ExeConstant("place.shiftX", 0x8002A63C, 0x0002, "sll v0,v0,0x4"),
        new ExeConstant("place.left", 0x8002A640, 0x2442, "addiu v0,v0,-0x40"),
        new ExeConstant("place.shiftY", 0x8002A65C, 0x0002, "sll v0,v0,0x3"),
        new ExeConstant("place.top", 0x8002A660, 0x2442, "addiu v0,v0,-0x18"),
        new ExeConstant("done.v", 0x8002A6B4, 0x3403, "ori v1,zero,0x58"),
        new ExeConstant("done.width", 0x8002A6B8, 0x3402, "ori v0,zero,0x38"),
        // RunVsTeamSelect @ 0x80031E98: the rows of the first screen shrink, the panels grow.
        new ExeConstant("rows.shrinkStart", 0x800320DC, 0x3410, "ori s0,zero,0xe61"),
        new ExeConstant("rows.shrinkStep", 0x80032100, 0x2610, "addiu s0,s0,-0x199"),
        new ExeConstant("panel.growCount", 0x8003216C, 0x2A62, "slti v0,s3,0xa"),
        new ExeConstant("panel.growStep", 0x80032174, 0x2610, "addiu s0,s0,0x199"),
        new ExeConstant("panel.endScale", 0x8003217C, 0x3402, "ori v0,zero,0x1000"),
        // The plates of the three modes.
        new ExeConstant("plate1P.u", 0x800321AC, 0x3402, "ori v0,zero,0x98"),
        new ExeConstant("plate1P.v", 0x800321D0, 0x3403, "ori v1,zero,0xb8"),
        new ExeConstant("plate2P.v", 0x800321F0, 0x3402, "ori v0,zero,0xd8"),
        new ExeConstant("plateCom.u", 0x80032208, 0x3402, "ori v0,zero,0x69"),
        new ExeConstant("plateCom.v", 0x80032218, 0x3402, "ori v0,zero,0x68"),
        new ExeConstant("plate.fadeStep", 0x8003229C, 0x2673, "addiu s3,s3,0x8"),
        new ExeConstant("plate.fadeEnd", 0x800322A0, 0x2A62, "slti v0,s3,0x80"),
        // An empty place, and the image of a character: 48 x 48 texels of 4 bits, with one of the palettes 7 to a line.
        new ExeConstant("empty.u", 0x80032308, 0x3402, "ori v0,zero,0x38"),
        new ExeConstant("empty.v", 0x8003231C, 0x3402, "ori v0,zero,0x58"),
        new ExeConstant("empty.clutX", 0x80032330, 0x3402, "ori v0,zero,0x170"),
        new ExeConstant("empty.clutY", 0x80032344, 0x3402, "ori v0,zero,0x1f9"),
        new ExeConstant("portrait.tpage", 0x80032370, 0x3402, "ori v0,zero,0x1f"),
        new ExeConstant("portrait.clutShiftX", 0x800323E8, 0x0004, "sll a0,a0,0x4"),
        new ExeConstant("portrait.lineDivisor.hi", 0x800323B0, 0x3C06, "lui a2,0x2492"),
        new ExeConstant("portrait.lineDivisor.lo", 0x800323BC, 0x34C6, "ori a2,a2,0x4925"),
        new ExeConstant("portrait.clutX", 0x800323EC, 0x2484, "addiu a0,a0,0x100"),
        new ExeConstant("portrait.clutY", 0x80032430, 0x2442, "addiu v0,v0,0x1fb"),
        new ExeConstant("portrait.fadeShift", 0x800324D0, 0x0011, "sll s0,s1,0x4"),
        new ExeConstant("portrait.columns", 0x80032528, 0x2A62, "slti v0,s3,0x3"),
        new ExeConstant("portrait.fadeCount", 0x80032538, 0x2A22, "slti v0,s1,0x4"),
        new ExeConstant("done.fadeCount", 0x80032578, 0x2A62, "slti v0,s3,0x4"),
        // The input.
        new ExeConstant("column.count", 0x80032738, 0x2A82, "slti v0,s4,0x4"),
        new ExeConstant("level.dimmed", 0x80032594, 0x3410, "ori s0,zero,0x40"),
        new ExeConstant("level.selected", 0x800332EC, 0x3403, "ori v1,zero,0x80"),
        new ExeConstant("input.repeatDelay", 0x80032678, 0x2842, "slti v0,v0,0xd"),
        new ExeConstant("input.repeatDivisor.hi", 0x80032AE8, 0x3C02, "lui v0,0x6666"),
        new ExeConstant("input.repeatDivisor.lo", 0x80032AF0, 0x3442, "ori v0,v0,0x6667"),
        new ExeConstant("input.submitMask", 0x800328E8, 0x32A2, "andi v0,s5,0x20"),
        new ExeConstant("input.cancelMask", 0x80032A38, 0x32A2, "andi v0,s5,0x40"),
        // The plate that ends the choice.
        new ExeConstant("start.y", 0x800333E0, 0x2402, "addiu v0,zero,-0x18"),
        new ExeConstant("start.v", 0x800333F4, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("start.width", 0x80033400, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("start.height", 0x8003340C, 0x3402, "ori v0,zero,0x30"),
        new ExeConstant("start.pivotX", 0x80033418, 0x3402, "ori v0,zero,0x80"),
        new ExeConstant("start.clutY", 0x80033424, 0x3402, "ori v0,zero,0x1ff"),
        new ExeConstant("start.growStep", 0x8003344C, 0x2610, "addiu s0,s0,0xcc"),
        new ExeConstant("start.growCount", 0x80033454, 0x2A62, "slti v0,s3,0x15"),
        new ExeConstant("start.endScale", 0x8003345C, 0x3402, "ori v0,zero,0x1000"),
        // FUN_8002cc04 @ 0x8002CC04, the departure: the balls turn and close in, then burst from the centre.
        new ExeConstant("orbit.startRadius", 0x8002CCC8, 0x3416, "ori s6,zero,0x104"),
        new ExeConstant("orbit.startScale", 0x8002CCFC, 0x3407, "ori a3,zero,0x3000"),
        new ExeConstant("orbit.ballCount", 0x8002CED0, 0x2A62, "slti v0,s3,0x7"),
        new ExeConstant("orbit.angleStep", 0x8002CEEC, 0x2442, "addiu v0,v0,0xf"),
        new ExeConstant("orbit.radiusStep", 0x8002CF1C, 0x26D6, "addiu s6,s6,-0x8"),
        new ExeConstant("orbit.scaleStep", 0x8002CF48, 0x2442, "addiu v0,v0,-0x15e"),
        new ExeConstant("orbit.endRadius", 0x8002CF7C, 0x2842, "slti v0,v0,0x15"),
        new ExeConstant("burst.angle2", 0x8002D00C, 0x3402, "ori v0,zero,0x3c"),
        new ExeConstant("burst.angle3", 0x8002D014, 0x3402, "ori v0,zero,0x78"),
        new ExeConstant("burst.angle4", 0x8002D01C, 0x3402, "ori v0,zero,0xb4"),
        new ExeConstant("burst.angle5", 0x8002D024, 0x3402, "ori v0,zero,0xf0"),
        new ExeConstant("burst.angle6", 0x8002D02C, 0x3402, "ori v0,zero,0x12c"),
        new ExeConstant("burst.endScale", 0x8002D054, 0x2842, "slti v0,v0,0x55f0"),
        new ExeConstant("burst.delayShift", 0x8002D084, 0x0002, "sll v0,v0,0x3"),
        new ExeConstant("burst.radiusStep", 0x8002D1E4, 0x2463, "addiu v1,v1,0xc"),
        new ExeConstant("burst.ballCount", 0x8002D1EC, 0x2A62, "slti v0,s3,0x7"),
        new ExeConstant("burst.growStep", 0x8002D23C, 0x2442, "addiu v0,v0,0x190"),
        new ExeConstant("burst.centreStart", 0x8002D270, 0x2842, "slti v0,v0,0x30"),
        new ExeConstant("burst.centreGrowStep", 0x8002D2B8, 0x2463, "addiu v1,v1,0x190"),
    };

    /// <summary>The angle of each ball, in degrees, when the departure starts.</summary>
    public const uint DepartureAngleTableAddress = 0x80020638;

    /// <summary>The highest index of the list the player can reach, for each of the 8 steps of the story mode.</summary>
    public const uint LastIndexTableAddress = 0x80055A68;

    /// <summary>The number of the image of each character, in the order of the list.</summary>
    public const uint PortraitTableAddress = 0x800206A8;

    /// <summary>The number of the fighter of each character, in the order of the list: what VS.EXE receives.</summary>
    public const uint FighterTableAddress = 0x800206CC;

    /// <summary>The number of fighters of VS.EXE, which count from 1.</summary>
    public const int FighterCount = 38;

    private const int StoryStepCount = 8;

    private readonly IReadOnlyDictionary<string, int> _values;

    private VsSelectConstants(IReadOnlyDictionary<string, int> values, PsxExeFile exe)
    {
        _values = values;
        // Every character is available (author, 2026-12-23), so only the last step of the story counts.
        int count = exe.Read(LastIndexTableAddress, StoryStepCount)[^1] + 1;
        Fighters = ReadBytes(exe, FighterTableAddress, count);
        Portraits = ReadBytes(exe, PortraitTableAddress, count);
        DepartureAngles = exe.ReadInt16s(DepartureAngleTableAddress, Get("orbit.ballCount")).Select(angle => (int)angle).ToArray();
        if (Fighters.Distinct().Count() != count || Fighters.Any(fighter => fighter is < 1 or > FighterCount))
            throw new InvalidDataException($"SELECT.EXE: the list at 0x{FighterTableAddress:X8} is not {count} different fighters.");
        if (!Portraits.Order().SequenceEqual(Enumerable.Range(0, count)))
            throw new InvalidDataException($"SELECT.EXE: the table at 0x{PortraitTableAddress:X8} does not give each character its own image.");
    }

    /// <summary>The numbers of the fighters the player can choose, in the order of the list.</summary>
    public IReadOnlyList<int> Fighters { get; }

    /// <summary>The number of the image of each fighter of <see cref="Fighters"/>.</summary>
    public IReadOnlyList<int> Portraits { get; }

    /// <summary>The angle of each ball, in degrees, when the departure starts.</summary>
    public IReadOnlyList<int> DepartureAngles { get; }

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not a PS-X EXE, an address is outside its text, or an
    /// instruction or a table differs; the message names it.</exception>
    public static VsSelectConstants Read(string selectExePath)
    {
        byte[] file = File.ReadAllBytes(selectExePath);
        return new VsSelectConstants(
            PsxExecutable.FromBytes(file, selectExePath).ReadConstants(Table), new PsxExeFile(file, selectExePath));
    }

    private static IReadOnlyList<int> ReadBytes(PsxExeFile exe, uint address, int count)
        => exe.Read(address, count).ToArray().Select(value => (int)value).ToArray();
}
