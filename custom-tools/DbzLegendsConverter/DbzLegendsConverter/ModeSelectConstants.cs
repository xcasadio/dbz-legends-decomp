using System.Buffers.Binary;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The mode select menu: positions, sizes, steps and tables read from SELECT.EXE, each checked against the instruction that
/// carries it. Positions are from the centre of the screen, as the game writes them. The addresses come from the disassembly
/// of the functions named below; the C# port is DbzLegendsRemaster/SELECT_EXE (MenuIntro.cs, ModeMenu.cs).
/// </summary>
/// <remarks>A u, a v or a clut x the table does not name is 0. See docs/MODE_SELECT_STUDY.md.</remarks>
public sealed class ModeSelectConstants
{
    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // BuildModeMenuScreen @ 0x8002EA8C, the vertical bands: odd ones come from below, even ones from above, 8 pixels an image.
        new ExeConstant("wall.tpage", 0x8002EB38, 0x3409, "ori t1,zero,0xe"),
        new ExeConstant("wall.u", 0x8002EB44, 0x3406, "ori a2,zero,0x9"),
        new ExeConstant("wall.width", 0x8002EB48, 0x3405, "ori a1,zero,0x3b"),
        new ExeConstant("wall.height", 0x8002EB7C, 0x3402, "ori v0,zero,0xf0"),
        new ExeConstant("wall.clutX", 0x8002EBB8, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("wall.clutY", 0x8002EBCC, 0x3402, "ori v0,zero,0x1f0"),
        new ExeConstant("wall.attributeHigh", 0x8002EBE0, 0x3C02, "lui v0,0x100"),
        new ExeConstant("wall.startX", 0x8002EB50, 0x2404, "addiu a0,zero,-0xb3"),
        new ExeConstant("wall.spacing", 0x8002EC34, 0x2484, "addiu a0,a0,0x3b"),
        new ExeConstant("wall.aboveY", 0x8002EB40, 0x2407, "addiu a3,zero,-0x168"),
        new ExeConstant("wall.belowY", 0x8002EB3C, 0x3408, "ori t0,zero,0x78"),
        new ExeConstant("wall.first", 0x8002EB34, 0x340B, "ori t3,zero,0x3c"),
        new ExeConstant("wall.end", 0x8002EC64, 0x2962, "slti v0,t3,0x42"),
        new ExeConstant("wall.downStep", 0x8002EC58, 0x2462, "addiu v0,v1,0x8"),
        new ExeConstant("wall.upStep", 0x8002EC54, 0x2462, "addiu v0,v1,-0x8"),
        new ExeConstant("wall.y", 0x8002EC80, 0x2402, "addiu v0,zero,-0x78"),
        // Then the band that stays, and those that slide under it: five to its right, two to its left. Four steps move them by one band.
        new ExeConstant("band.x", 0x8002EC94, 0x2403, "addiu v1,zero,-0x78"),
        new ExeConstant("wall.right0X", 0x8002EC98, 0x2402, "addiu v0,zero,-0x3d"),
        new ExeConstant("wall.right1X", 0x8002ECA8, 0x2402, "addiu v0,zero,-0x2"),
        new ExeConstant("wall.right2X", 0x8002ECB4, 0x3402, "ori v0,zero,0x39"),
        new ExeConstant("wall.right3X", 0x8002ECC0, 0x3402, "ori v0,zero,0x74"),
        new ExeConstant("wall.right4X", 0x8002ECCC, 0x3402, "ori v0,zero,0xaf"),
        new ExeConstant("wall.left0X", 0x8002ECD8, 0x2402, "addiu v0,zero,-0xb3"),
        new ExeConstant("wall.left1X", 0x8002ECE4, 0x2402, "addiu v0,zero,-0xee"),
        new ExeConstant("wall.rightStep", 0x8002F4F8, 0x2442, "addiu v0,v0,-0xf"),
        new ExeConstant("wall.rightLastStep", 0x8002FCC8, 0x2442, "addiu v0,v0,-0xe"),
        new ExeConstant("wall.leftStep", 0x8002F534, 0x2463, "addiu v1,v1,0xf"),
        new ExeConstant("wall.leftLastStep", 0x8002FD04, 0x2463, "addiu v1,v1,0xe"),
        // The rows. All start dimmed, to the right of the screen.
        new ExeConstant("sheet.tpage", 0x8002ED0C, 0x340A, "ori t2,zero,0xa"),
        new ExeConstant("sheet.clutX", 0x8002ED20, 0x3406, "ori a2,zero,0x170"),
        new ExeConstant("sheet.clutY", 0x8002ED24, 0x3405, "ori a1,zero,0x1fa"),
        new ExeConstant("row.startX", 0x8002ED10, 0x3409, "ori t1,zero,0xa0"),
        new ExeConstant("row.width", 0x8002ED14, 0x3408, "ori t0,zero,0x90"),
        new ExeConstant("row.height", 0x8002ED18, 0x3407, "ori a3,zero,0x18"),
        new ExeConstant("row.dimmed", 0x8002ED1C, 0x3404, "ori a0,zero,0x40"),
        new ExeConstant("row0.y", 0x8002F03C, 0x2402, "addiu v0,zero,-0x30"),
        new ExeConstant("row1.y", 0x8002F054, 0x2402, "addiu v0,zero,-0x10"),
        new ExeConstant("row2.y", 0x8002F06C, 0x3402, "ori v0,zero,0x10"),
        new ExeConstant("campaign.v", 0x8002F048, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("versus.v", 0x8002F060, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("options.v", 0x8002F098, 0x3403, "ori v1,zero,0x70"),
        // The empty plates left behind the rows, three a row: x = base - 60 * (2 - n), y = first + 32 * row.
        new ExeConstant("plate.v", 0x8002EDE8, 0x3402, "ori v0,zero,0xd0"),
        new ExeConstant("plate.width", 0x8002EDFC, 0x3402, "ori v0,zero,0x90"),
        new ExeConstant("plate.height", 0x8002EE10, 0x3402, "ori v0,zero,0x18"),
        new ExeConstant("plate.level", 0x8002EDDC, 0x3406, "ori a2,zero,0x40"),
        new ExeConstant("plate.last", 0x8002EDD8, 0x3408, "ori t0,zero,0x2"),
        new ExeConstant("plate.baseX", 0x8002EE6C, 0x3402, "ori v0,zero,0x10"),
        new ExeConstant("plate.firstY", 0x8002EE78, 0x2484, "addiu a0,a0,-0x50"),
        // The title, and the three copies it leaves behind.
        new ExeConstant("title.startX", 0x8002EF24, 0x2402, "addiu v0,zero,-0x150"),
        new ExeConstant("title.y", 0x8002EF2C, 0x2402, "addiu v0,zero,-0x6c"),
        new ExeConstant("title.width", 0x8002EF34, 0x3402, "ori v0,zero,0xb0"),
        new ExeConstant("title.height", 0x8002EF3C, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("titleCopy.0x", 0x8002F014, 0x2402, "addiu v0,zero,-0x6e"),
        new ExeConstant("titleCopy.1x", 0x8002F020, 0x2402, "addiu v0,zero,-0x87"),
        new ExeConstant("titleCopy.2x", 0x8002F02C, 0x2402, "addiu v0,zero,-0xa0"),
        // The portraits, above the screen.
        new ExeConstant("portrait.tpage", 0x8002F0D8, 0x3409, "ori t1,zero,0x1a"),
        new ExeConstant("portrait.x", 0x8002F0DC, 0x3408, "ori t0,zero,0x40"),
        new ExeConstant("portrait.startY", 0x8002F0E0, 0x2407, "addiu a3,zero,-0xc0"),
        new ExeConstant("portrait.width", 0x8002F0E4, 0x3406, "ori a2,zero,0x50"),
        new ExeConstant("portrait.height", 0x8002F0E8, 0x3405, "ori a1,zero,0x30"),
        new ExeConstant("portrait.attributeHigh", 0x8002F26C, 0x3C03, "lui v1,0x100"),
        new ExeConstant("campaign.portraitClutY", 0x8002F1E0, 0x2482, "addiu v0,a0,0x1f5"),
        new ExeConstant("versus.portraitV", 0x8002F17C, 0x3403, "ori v1,zero,0x90"),
        new ExeConstant("versus.portraitClutY", 0x8002F188, 0x3402, "ori v0,zero,0x1fd"),
        new ExeConstant("options.portraitU", 0x8002F1A8, 0x3407, "ori a3,zero,0x50"),
        new ExeConstant("options.portraitClutY", 0x8002F1AC, 0x3406, "ori a2,zero,0x1fe"),
        // The marble panel, and the three copies it leaves behind.
        new ExeConstant("panel.tpage", 0x8002F270, 0x3402, "ori v0,zero,0xe"),
        new ExeConstant("panel.x", 0x8002F27C, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("panel.startY", 0x8002F288, 0x2402, "addiu v0,zero,-0xd8"),
        new ExeConstant("panel.u", 0x8002F294, 0x3402, "ori v0,zero,0x48"),
        new ExeConstant("panel.v", 0x8002F2A0, 0x3402, "ori v0,zero,0x30"),
        new ExeConstant("panel.width", 0x8002F2AC, 0x3402, "ori v0,zero,0x7d"),
        new ExeConstant("panel.height", 0x8002F2B8, 0x3402, "ori v0,zero,0x60"),
        new ExeConstant("panel.clutX", 0x8002F2C4, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("panel.clutY", 0x8002F2D0, 0x3402, "ori v0,zero,0x1f0"),
        new ExeConstant("panelCopy.0y", 0x8002F3CC, 0x2402, "addiu v0,zero,-0x48"),
        new ExeConstant("panelCopy.1y", 0x8002F3D8, 0x2402, "addiu v0,zero,-0x60"),
        new ExeConstant("panelCopy.2y", 0x8002F3E4, 0x2402, "addiu v0,zero,-0x78"),
        // The logo. x and y are those of its point (mx, my); the scale is over 0x1000.
        new ExeConstant("logo.tpage", 0x8002F3F0, 0x3402, "ori v0,zero,0xe"),
        new ExeConstant("logo.startX", 0x8002F3FC, 0x2402, "addiu v0,zero,-0x29"),
        new ExeConstant("logo.startY", 0x8002F408, 0x2402, "addiu v0,zero,-0x59"),
        new ExeConstant("logo.u", 0x8002F414, 0x3402, "ori v0,zero,0x48"),
        new ExeConstant("logo.v", 0x8002F420, 0x3402, "ori v0,zero,0x7"),
        new ExeConstant("logo.width", 0x8002F42C, 0x3402, "ori v0,zero,0xa0"),
        new ExeConstant("logo.height", 0x8002F438, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("logo.clutX", 0x8002F444, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("logo.clutY", 0x8002F450, 0x3402, "ori v0,zero,0x1f0"),
        new ExeConstant("logo.pivotX", 0x8002F45C, 0x3402, "ori v0,zero,0x9f"),
        new ExeConstant("logo.pivotY", 0x8002F468, 0x3402, "ori v0,zero,0x27"),
        new ExeConstant("logo.startScale", 0x8002F47C, 0x3403, "ori v1,zero,0x4000"),
        // One step in four is longer. The rows move until they pass row.moveAbove, then the logo comes.
        new ExeConstant("row.moveAbove", 0x8002F544, 0x2863, "slti v1,v1,-0x87"),
        new ExeConstant("title.moveBelow", 0x8002F55C, 0x2842, "slti v0,v0,-0x50"),
        new ExeConstant("title.longStep", 0x8002F564, 0x2462, "addiu v0,v1,0xc"),
        new ExeConstant("title.step", 0x8002F8DC, 0x2462, "addiu v0,v1,0x4"),
        new ExeConstant("row.longStep", 0x8002F5CC, 0x2484, "addiu a0,a0,-0x10"),
        new ExeConstant("row.step", 0x8002F8EC, 0x2442, "addiu v0,v0,-0x4"),
        new ExeConstant("panel.moveBelow", 0x8002F6A0, 0x2842, "slti v0,v0,-0x30"),
        new ExeConstant("panel.longStep", 0x8002F6A8, 0x2484, "addiu a0,a0,0x8"),
        new ExeConstant("panel.step", 0x8002F924, 0x2442, "addiu v0,v0,0x4"),
        new ExeConstant("logo.moveBelow", 0x8002F7C8, 0x2842, "slti v0,v0,0x9f"),
        new ExeConstant("logo.longStep", 0x8002F7D0, 0x2482, "addiu v0,a0,0x10"),
        new ExeConstant("logo.step", 0x8002FA00, 0x2482, "addiu v0,a0,0x8"),
        new ExeConstant("logo.endScale", 0x8002F7EC, 0x2882, "slti v0,a0,0x1001"),
        new ExeConstant("logo.copyCount", 0x8002F7B0, 0x2962, "slti v0,t3,0xa"),
        new ExeConstant("logo.longShrink.lo", 0x8002F800, 0x3C10, "lui s0,0x47ae"),
        new ExeConstant("logo.longShrink.lo2", 0x8002F804, 0x3610, "ori s0,s0,0x147b"),
        new ExeConstant("logo.longShrink.hi", 0x8002F808, 0x3C11, "lui s1,0x4074"),
        new ExeConstant("logo.longShrink.hi2", 0x8002F80C, 0x3631, "ori s1,s1,0x82e1"),
        new ExeConstant("logo.shrink.hi", 0x8002FA34, 0x3C11, "lui s1,0x407e"),
        new ExeConstant("logo.shrink.hi2", 0x8002FA38, 0x3631, "ori s1,s1,0xb800"),
        // The flash: a white image over the screen, then three darker levels, two images each.
        new ExeConstant("flash.tpage", 0x8002FF68, 0x3402, "ori v0,zero,0x17"),
        new ExeConstant("flash.x", 0x8002FF74, 0x2402, "addiu v0,zero,-0xa0"),
        new ExeConstant("flash.y", 0x8002FF80, 0x2402, "addiu v0,zero,-0x78"),
        new ExeConstant("flash.u", 0x8002FF8C, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("flash.v", 0x8002FF98, 0x3402, "ori v0,zero,0xbd"),
        new ExeConstant("flash.width", 0x8002FFA4, 0x3402, "ori v0,zero,0x50"),
        new ExeConstant("flash.height", 0x8002FFB0, 0x3402, "ori v0,zero,0x32"),
        new ExeConstant("flash.clutX", 0x8002FFBC, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("flash.clutY", 0x8002FFC8, 0x3402, "ori v0,zero,0x1f2"),
        new ExeConstant("flash.scaleX", 0x8002FFD4, 0x3402, "ori v0,zero,0x4000"),
        new ExeConstant("flash.scaleY", 0x8002FFE0, 0x3402, "ori v0,zero,0x6000"),
        new ExeConstant("flash.attributeHigh", 0x8002FFEC, 0x3C02, "lui v0,0x100"),
        new ExeConstant("flash.level0", 0x8002FFF8, 0x3402, "ori v0,zero,0x80"),
        new ExeConstant("flash.level1", 0x8003006C, 0x3402, "ori v0,zero,0x60"),
        new ExeConstant("flash.level2", 0x80030098, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("flash.level3", 0x800300BC, 0x3402, "ori v0,zero,0x20"),
        // The seven dragon balls and their stars.
        new ExeConstant("ball.tpage", 0x80030190, 0x340E, "ori t6,zero,0x1d"),
        new ExeConstant("ball.pivot", 0x80030194, 0x340F, "ori t7,zero,0x23"),
        new ExeConstant("ball.clutY", 0x80030198, 0x340D, "ori t5,zero,0x1f4"),
        new ExeConstant("ball.attributeHigh", 0x8003019C, 0x3C0C, "lui t4,0x100"),
        new ExeConstant("ball.v", 0x800301E8, 0x3402, "ori v0,zero,0x78"),
        new ExeConstant("ball.width", 0x80030200, 0x3402, "ori v0,zero,0x47"),
        new ExeConstant("ball.height", 0x80030218, 0x3402, "ori v0,zero,0x46"),
        new ExeConstant("ball.count", 0x8003041C, 0x2962, "slti v0,t3,0x7"),
        new ExeConstant("star.u", 0x800302E0, 0x3402, "ori v0,zero,0x4b"),
        new ExeConstant("star.width", 0x8003032C, 0x3402, "ori v0,zero,0x9"),
        new ExeConstant("star.height", 0x80030350, 0x3402, "ori v0,zero,0x8"),
        new ExeConstant("star.pivot", 0x800301A0, 0x340A, "ori t2,zero,0x4"),
        // RunModeMenu @ 0x800283A0: the balls turn on an ellipse whose radius shrinks by one an image, and is set again once they are out of the screen.
        new ExeConstant("orbit.startRadius", 0x80028410, 0x3415, "ori s5,zero,0xfa"),
        new ExeConstant("orbit.radiusStep", 0x8002888C, 0x26B0, "addiu s0,s5,-0x1"),
        new ExeConstant("orbit.angleStep", 0x8002885C, 0x2442, "addiu v0,v0,0x2"),
        new ExeConstant("orbit.angleCount", 0x8002886C, 0x2C42, "sltiu v0,v0,0x168"),
        new ExeConstant("orbit.sineScale.hi", 0x800286C0, 0x3C07, "lui a3,0x40b0"),
        new ExeConstant("orbit.longAxis.lo", 0x800286D8, 0x3C06, "lui a2,0x3333"),
        new ExeConstant("orbit.longAxis.lo2", 0x800286DC, 0x34C6, "ori a2,a2,0x3333"),
        new ExeConstant("orbit.longAxis.hi", 0x800286E0, 0x3C07, "lui a3,0x3ff3"),
        new ExeConstant("orbit.longAxis.hi2", 0x800286E4, 0x34E7, "ori a3,a3,0x3333"),
        new ExeConstant("orbit.shortAxis.lo", 0x800286F0, 0x3C06, "lui a2,0x9999"),
        new ExeConstant("orbit.shortAxis.lo2", 0x800286F4, 0x34C6, "ori a2,a2,0x999a"),
        new ExeConstant("orbit.shortAxis.hi", 0x800286F8, 0x3C07, "lui a3,0x3fe9"),
        new ExeConstant("orbit.shortAxis.hi2", 0x800286FC, 0x34E7, "ori a3,a3,0x9999"),
        new ExeConstant("orbit.wideLimit.hi", 0x80028818, 0x3C07, "lui a3,0xc070"),
        new ExeConstant("orbit.wideLimit.hi2", 0x8002881C, 0x34E7, "ori a3,a3,0x4000"),
        new ExeConstant("orbit.tallLimit.hi", 0x800287F4, 0x3C07, "lui a3,0xc073"),
        new ExeConstant("orbit.tallLimit.hi2", 0x800287F8, 0x34E7, "ori a3,a3,0x8000"),
        new ExeConstant("orbit.wideRadius", 0x80028834, 0x3415, "ori s5,zero,0x104"),
        new ExeConstant("orbit.tallRadius", 0x80028838, 0x3415, "ori s5,zero,0x138"),
        // RunModeMenu: the chosen row, and the input.
        new ExeConstant("row.selected", 0x80028894, 0x3404, "ori a0,zero,0x80"),
        new ExeConstant("input.repeatDelay", 0x8002861C, 0x2902, "slti v0,t0,0xd"),
        new ExeConstant("input.repeatDivisor.hi", 0x80028628, 0x3C02, "lui v0,0x6666"),
        new ExeConstant("input.repeatDivisor.lo", 0x8002862C, 0x3442, "ori v0,v0,0x6667"),
        new ExeConstant("input.submitMask", 0x80028604, 0x3042, "andi v0,v0,0x20"),
        // BuildOptionsScreen @ 0x8002B2DC and UnwindOptionsScreen @ 0x8002BCBC: how the menu makes way for the options screen, and comes back.
        new ExeConstant("leave.titleStep", 0x8002B98C, 0x2442, "addiu v0,v0,-0x4"),
        new ExeConstant("leave.rowStep", 0x8002B998, 0x2463, "addiu v1,v1,-0x8"),
        new ExeConstant("leave.panelStep", 0x8002B9C8, 0x2463, "addiu v1,v1,0x4"),
        new ExeConstant("return.titleStep", 0x8002BD04, 0x2442, "addiu v0,v0,0x4"),
        new ExeConstant("return.rowStep", 0x8002BD10, 0x2463, "addiu v1,v1,0x8"),
        new ExeConstant("return.panelStep", 0x8002BD40, 0x2463, "addiu v1,v1,-0x4"),
        // FUN_80033630: where the stars are on each ball. A coordinate it does not name is that of the ball.
        new ExeConstant("star.1.0.x", 0x80033688, 0x2442, "addiu v0,v0,-0xa"),
        new ExeConstant("star.1.1.x", 0x800336C8, 0x2442, "addiu v0,v0,0xa"),
        new ExeConstant("star.2.0.x", 0x80033708, 0x2442, "addiu v0,v0,-0xa"),
        new ExeConstant("star.2.0.y", 0x80033728, 0x2442, "addiu v0,v0,0xa"),
        new ExeConstant("star.2.1.x", 0x80033748, 0x2442, "addiu v0,v0,0xa"),
        new ExeConstant("star.2.1.y", 0x80033768, 0x2442, "addiu v0,v0,0xa"),
        new ExeConstant("star.2.2.y", 0x800337A8, 0x2442, "addiu v0,v0,-0xa"),
        new ExeConstant("star.3.0.x", 0x800337C8, 0x2442, "addiu v0,v0,-0xe"),
        new ExeConstant("star.3.0.y", 0x800337E8, 0x2442, "addiu v0,v0,-0x8"),
        new ExeConstant("star.3.1.x", 0x80033808, 0x2442, "addiu v0,v0,0x9"),
        new ExeConstant("star.3.1.y", 0x80033828, 0x2442, "addiu v0,v0,-0x9"),
        new ExeConstant("star.3.2.x", 0x80033848, 0x2442, "addiu v0,v0,-0xf"),
        new ExeConstant("star.3.2.y", 0x80033868, 0x2442, "addiu v0,v0,0xc"),
        new ExeConstant("star.3.3.x", 0x80033888, 0x2442, "addiu v0,v0,0xa"),
        new ExeConstant("star.3.3.y", 0x800338A8, 0x2442, "addiu v0,v0,0xc"),
        new ExeConstant("star.4.0.x", 0x800338C8, 0x2442, "addiu v0,v0,-0x2"),
        new ExeConstant("star.4.0.y", 0x800338E8, 0x2442, "addiu v0,v0,-0xe"),
        new ExeConstant("star.4.1.x", 0x80033908, 0x2442, "addiu v0,v0,0xf"),
        new ExeConstant("star.4.1.y", 0x80033928, 0x2442, "addiu v0,v0,-0x4"),
        new ExeConstant("star.4.2.x", 0x80033948, 0x2442, "addiu v0,v0,-0xc"),
        new ExeConstant("star.4.2.y", 0x80033968, 0x2442, "addiu v0,v0,0xf"),
        new ExeConstant("star.4.3.x", 0x80033988, 0x2442, "addiu v0,v0,0x9"),
        new ExeConstant("star.4.3.y", 0x800339A8, 0x2442, "addiu v0,v0,0xe"),
        new ExeConstant("star.4.4.x", 0x800339C8, 0x2442, "addiu v0,v0,-0x12"),
        new ExeConstant("star.4.4.y", 0x800339E8, 0x2442, "addiu v0,v0,-0x2"),
        new ExeConstant("star.5.0.x", 0x80033A08, 0x2442, "addiu v0,v0,-0x2"),
        new ExeConstant("star.5.0.y", 0x80033A28, 0x2442, "addiu v0,v0,-0xe"),
        new ExeConstant("star.5.1.x", 0x80033A48, 0x2442, "addiu v0,v0,0xf"),
        new ExeConstant("star.5.1.y", 0x80033A68, 0x2442, "addiu v0,v0,-0x4"),
        new ExeConstant("star.5.2.x", 0x80033A88, 0x2442, "addiu v0,v0,-0xc"),
        new ExeConstant("star.5.2.y", 0x80033AA8, 0x2442, "addiu v0,v0,0xf"),
        new ExeConstant("star.5.3.x", 0x80033AC8, 0x2442, "addiu v0,v0,0x9"),
        new ExeConstant("star.5.3.y", 0x80033AE8, 0x2442, "addiu v0,v0,0xe"),
        new ExeConstant("star.5.4.x", 0x80033B08, 0x2442, "addiu v0,v0,-0x2"),
        new ExeConstant("star.5.4.y", 0x80033B28, 0x2442, "addiu v0,v0,0x1"),
        new ExeConstant("star.5.5.x", 0x80033B48, 0x2442, "addiu v0,v0,-0x12"),
        new ExeConstant("star.5.5.y", 0x80033B68, 0x2442, "addiu v0,v0,-0x2"),
        new ExeConstant("star.6.0.x", 0x80033B88, 0x2442, "addiu v0,v0,-0x2"),
        new ExeConstant("star.6.0.y", 0x80033BA8, 0x2442, "addiu v0,v0,-0x10"),
        new ExeConstant("star.6.1.x", 0x80033BC8, 0x2442, "addiu v0,v0,0xe"),
        new ExeConstant("star.6.1.y", 0x80033BE8, 0x2442, "addiu v0,v0,-0x8"),
        new ExeConstant("star.6.2.x", 0x80033C08, 0x2442, "addiu v0,v0,-0x11"),
        new ExeConstant("star.6.2.y", 0x80033C28, 0x2442, "addiu v0,v0,0xa"),
        new ExeConstant("star.6.3.x", 0x80033C48, 0x2442, "addiu v0,v0,0xe"),
        new ExeConstant("star.6.3.y", 0x80033C68, 0x2442, "addiu v0,v0,0xa"),
        new ExeConstant("star.6.4.x", 0x80033C88, 0x2442, "addiu v0,v0,-0x2"),
        new ExeConstant("star.6.4.y", 0x80033CA8, 0x2442, "addiu v0,v0,0x1"),
        new ExeConstant("star.6.5.x", 0x80033CC8, 0x2442, "addiu v0,v0,-0x11"),
        new ExeConstant("star.6.5.y", 0x80033CE8, 0x2442, "addiu v0,v0,-0x6"),
        new ExeConstant("star.6.6.x", 0x80033D08, 0x2442, "addiu v0,v0,-0x1"),
        new ExeConstant("star.6.6.y", 0x80033D28, 0x2442, "addiu v0,v0,0x12"),
    };

    /// <summary>The angle of each ball when the menu appears, in degrees (RunModeMenu).</summary>
    public const uint StartAngleTableAddress = 0x800205E4;

    /// <summary>The v of each star, ball after ball: one star on the first, seven on the last (BuildModeMenuScreen).</summary>
    public const uint StarVTableAddress = 0x80020648;

    /// <summary>The sine of 0 to 450 degrees, times 0x1000; the cosine is read 90 entries further.</summary>
    public const uint SineTableAddress = 0x8004F464;

    private const int SineCount = 451;
    private const int QuarterTurn = 90;

    private readonly IReadOnlyDictionary<string, int> _values;
    private readonly IReadOnlyList<int> _sines;

    private ModeSelectConstants(IReadOnlyDictionary<string, int> values, PsxExeFile exe)
    {
        _values = values;
        _sines = ReadHalfwords(exe, SineTableAddress, SineCount);
        BallCount = Get("ball.count");
        StartAngles = ReadHalfwords(exe, StartAngleTableAddress, BallCount);
        StarV = exe.Read(StarVTableAddress, BallCount * (BallCount + 1) / 2).ToArray().Select(value => (int)value).ToArray();
        if (Get("orbit.angleCount") != 4 * QuarterTurn || Sine(0) != 0 || Cosine(QuarterTurn) != 0)
            throw new InvalidDataException("SELECT.EXE: the table of sines is not one entry a degree.");
    }

    public int BallCount { get; }

    public IReadOnlyList<int> StartAngles { get; }

    public IReadOnlyList<int> StarV { get; }

    public int Get(string name) => _values[name];

    /// <summary>Where a star is from the centre of its ball.</summary>
    /// <param name="ball">From 0; ball n has n + 1 stars.</param>
    public (int X, int Y) StarOffset(int ball, int star)
        => (_values.GetValueOrDefault($"star.{ball}.{star}.x"), _values.GetValueOrDefault($"star.{ball}.{star}.y"));

    public int Sine(int degrees) => _sines[degrees];

    public int Cosine(int degrees) => _sines[degrees + QuarterTurn];

    /// <summary>A double the code loads as one to four halves; those it does not load are 0.</summary>
    public double GetDouble(string name)
    {
        ulong Half(string part, int shift) => (ulong)(uint)_values.GetValueOrDefault(name + part) << shift;
        return BitConverter.UInt64BitsToDouble((ulong)(uint)Get(name + ".hi") << 48 | Half(".hi2", 32) | Half(".lo", 16) | Half(".lo2", 0));
    }

    /// <exception cref="InvalidDataException">The file is not a PS-X EXE, an address is outside its text, or an
    /// instruction or a table differs; the message names it.</exception>
    public static ModeSelectConstants Read(string selectExePath)
    {
        byte[] file = File.ReadAllBytes(selectExePath);
        return new ModeSelectConstants(
            PsxExecutable.FromBytes(file, selectExePath).ReadConstants(Table), new PsxExeFile(file, selectExePath));
    }

    private static IReadOnlyList<int> ReadHalfwords(PsxExeFile exe, uint address, int count)
    {
        ReadOnlySpan<byte> bytes = exe.Read(address, count * 2);
        var values = new int[count];
        for (int i = 0; i < count; i++)
            values[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes[(i * 2)..]);

        return values;
    }
}
