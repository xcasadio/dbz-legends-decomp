using System.Buffers.Binary;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The options screen, its button screen and its messages: positions, sizes and tables read from SELECT.EXE, each checked
/// against the instruction that carries it. Positions are from the centre of the screen, as the game writes them.
/// The addresses come from the disassembly of the functions named below; the C# port is DbzLegendsRemaster/SELECT_EXE
/// (OptionsScreen.cs, SELECT_EXE_exe.cs, ButtonConfigScreen.cs, MemoryCard.cs, OverlayExit.cs).
/// </summary>
/// <remarks>A u or a v the table does not name is 0: InitializeSpriteArray @ 0x80030848 clears both.</remarks>
public sealed class SelectExeConstants
{
    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // FUN_80030698: GsInitGraph(0x140, 0xf0, ...). GsInit3D then puts the origin at the centre.
        new ExeConstant("display.width", 0x800306B0, 0x3404, "ori a0,zero,0x140"),
        new ExeConstant("display.height", 0x800306B4, 0x3405, "ori a1,zero,0xf0"),
        // BuildModeMenuScreen @ 0x8002EA8C: the vertical band and the logo of the mode menu, which stay in the options screen.
        // The two are on one 8-bit page. The band is sprite 0x3C, copied to 0x28; the logo is sprite 10, copied to 0.
        new ExeConstant("menu.tpage", 0x8002EB38, 0x3409, "ori t1,zero,0xe"),
        new ExeConstant("menu.height", 0x8002EB7C, 0x3402, "ori v0,zero,0xf0"),
        new ExeConstant("menu.clutX", 0x8002EBB8, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("menu.clutY", 0x8002EBCC, 0x3402, "ori v0,zero,0x1f0"),
        new ExeConstant("menu.attributeHigh", 0x8002EBE0, 0x3C02, "lui v0,0x100"),
        new ExeConstant("band.u", 0x8002EB44, 0x3406, "ori a2,zero,0x9"),
        new ExeConstant("band.width", 0x8002EB48, 0x3405, "ori a1,zero,0x3b"),
        new ExeConstant("band.x", 0x8002EC94, 0x2403, "addiu v1,zero,-0x78"),
        // The logo moves by the same steps in x and in y until x reaches its end.
        new ExeConstant("logo.startX", 0x8002F3FC, 0x2402, "addiu v0,zero,-0x29"),
        new ExeConstant("logo.startY", 0x8002F408, 0x2402, "addiu v0,zero,-0x59"),
        new ExeConstant("logo.u", 0x8002F414, 0x3402, "ori v0,zero,0x48"),
        new ExeConstant("logo.v", 0x8002F420, 0x3402, "ori v0,zero,0x7"),
        new ExeConstant("logo.width", 0x8002F42C, 0x3402, "ori v0,zero,0xa0"),
        new ExeConstant("logo.height", 0x8002F438, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("logo.pivotX", 0x8002F45C, 0x3402, "ori v0,zero,0x9f"),
        new ExeConstant("logo.pivotY", 0x8002F468, 0x3402, "ori v0,zero,0x27"),
        new ExeConstant("logo.endX", 0x8002F7C8, 0x2842, "slti v0,v0,0x9f"),
        // BuildOptionsScreen @ 0x8002B2DC: the background, two halves of one 8-bit image.
        new ExeConstant("background.leftTPage", 0x8002B384, 0x3403, "ori v1,zero,0x10"),
        new ExeConstant("background.rightTPage", 0x8002B3AC, 0x3402, "ori v0,zero,0x12"),
        new ExeConstant("background.leftX", 0x8002B38C, 0x2402, "addiu v0,zero,-0xa0"),
        new ExeConstant("background.rightX", 0x8002B3B8, 0x3402, "ori v0,zero,0x60"),
        new ExeConstant("background.y", 0x8002B390, 0x2407, "addiu a3,zero,-0x78"),
        new ExeConstant("background.width", 0x8002B394, 0x3406, "ori a2,zero,0x100"),
        new ExeConstant("background.height", 0x8002B398, 0x3405, "ori a1,zero,0xf0"),
        new ExeConstant("background.clutY", 0x8002B39C, 0x3404, "ori a0,zero,0x1f0"),
        new ExeConstant("background.attributeHigh", 0x8002B3A0, 0x3C03, "lui v1,0x100"),
        // The sheet the title, the labels, the values and the actions are cut from.
        new ExeConstant("sheet.tpage", 0x8002B490, 0x3406, "ori a2,zero,0xb"),
        new ExeConstant("sheet.rowHeight", 0x8002B494, 0x3405, "ori a1,zero,0x10"),
        new ExeConstant("sheet.clutX", 0x8002B498, 0x3404, "ori a0,zero,0x170"),
        new ExeConstant("sheet.clutY", 0x8002B49C, 0x3403, "ori v1,zero,0x1fb"),
        // The title and the four row labels. x and y are those of the point (mx, my) of the sprite.
        new ExeConstant("title.x", 0x8002B604, 0x2402, "addiu v0,zero,-0x3c"),
        new ExeConstant("title.width", 0x8002B610, 0x3402, "ori v0,zero,0x88"),
        new ExeConstant("title.height", 0x8002B61C, 0x3402, "ori v0,zero,0x20"),
        new ExeConstant("title.pivotX", 0x8002B628, 0x3402, "ori v0,zero,0x44"),
        new ExeConstant("title.pivotY", 0x8002B634, 0x3402, "ori v0,zero,0x10"),
        new ExeConstant("label.x", 0x8002B504, 0x2409, "addiu t1,zero,-0x58"),
        new ExeConstant("label.u", 0x8002B508, 0x3408, "ori t0,zero,0x70"),
        new ExeConstant("label.width", 0x8002B50C, 0x3407, "ori a3,zero,0x50"),
        new ExeConstant("label.pivotX", 0x8002B510, 0x3406, "ori a2,zero,0x28"),
        new ExeConstant("label.pivotY", 0x8002B514, 0x3405, "ori a1,zero,0x8"),
        new ExeConstant("label.dimmed", 0x8002B518, 0x3404, "ori a0,zero,0x40"),
        new ExeConstant("label.selected", 0x8002B5D0, 0x3403, "ori v1,zero,0x80"),
        new ExeConstant("label.musicV", 0x8002B640, 0x3402, "ori v0,zero,0x60"),
        new ExeConstant("label.difficultyV", 0x8002B64C, 0x3407, "ori a3,zero,0x70"),
        new ExeConstant("label.buttonsV", 0x8002B5D0, 0x3403, "ori v1,zero,0x80"),
        new ExeConstant("label.saveLoadV", 0x8002B658, 0x3402, "ori v0,zero,0x90"),
        // The boxes of the values, all shown. Their x is where the entrance starts; it slides them to the right.
        new ExeConstant("musicValue.y", 0x8002B690, 0x2405, "addiu a1,zero,-0x38"),
        new ExeConstant("musicValue.width", 0x8002B6D8, 0x3404, "ori a0,zero,0x58"),
        new ExeConstant("stereo.startX", 0x8002B6B8, 0x2406, "addiu a2,zero,-0xd0"),
        new ExeConstant("stereo.v", 0x8002B6C4, 0x3402, "ori v0,zero,0xd0"),
        new ExeConstant("mono.startX", 0x8002B6E4, 0x2402, "addiu v0,zero,-0x74"),
        new ExeConstant("mono.v", 0x8002B6F0, 0x3402, "ori v0,zero,0xe0"),
        new ExeConstant("difficultyValue.y", 0x8002B710, 0x2405, "addiu a1,zero,-0x18"),
        new ExeConstant("difficultyValue.u", 0x8002B64C, 0x3407, "ori a3,zero,0x70"),
        new ExeConstant("normal.startX", 0x8002B6B8, 0x2406, "addiu a2,zero,-0xd0"),
        new ExeConstant("normal.v", 0x8002B770, 0x3402, "ori v0,zero,0x30"),
        new ExeConstant("normal.width", 0x8002B77C, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("super.startX", 0x8002B788, 0x2406, "addiu a2,zero,-0x8c"),
        new ExeConstant("super.v", 0x8002B794, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("super.width", 0x8002B760, 0x3403, "ori v1,zero,0x38"),
        new ExeConstant("potara.startX", 0x8002B7A0, 0x2402, "addiu v0,zero,-0x50"),
        new ExeConstant("potara.v", 0x8002B7AC, 0x3402, "ori v0,zero,0x50"),
        new ExeConstant("potara.width", 0x8002B760, 0x3403, "ori v1,zero,0x38"),
        new ExeConstant("playerValue.y", 0x8002B828, 0x3403, "ori v1,zero,0x8"),
        new ExeConstant("playerValue.u", 0x8002B84C, 0x3405, "ori a1,zero,0xc0"),
        new ExeConstant("playerValue.width", 0x8002B85C, 0x3404, "ori a0,zero,0x38"),
        new ExeConstant("player1.startX", 0x8002B848, 0x2407, "addiu a3,zero,-0xd0"),
        new ExeConstant("player1.v", 0x8002B858, 0x3402, "ori v0,zero,0x60"),
        new ExeConstant("player2.startX", 0x8002B860, 0x2406, "addiu a2,zero,-0x94"),
        new ExeConstant("player2.v", 0x8002B86C, 0x3402, "ori v0,zero,0x70"),
        new ExeConstant("saveLoadValue.y", 0x8002B8F0, 0x3404, "ori a0,zero,0x28"),
        new ExeConstant("saveLoadValue.u", 0x8002B920, 0x3405, "ori a1,zero,0x88"),
        new ExeConstant("saveLoadValue.width", 0x8002B908, 0x3403, "ori v1,zero,0x38"),
        new ExeConstant("save.startX", 0x8002B914, 0x2402, "addiu v0,zero,-0xd0"),
        new ExeConstant("load.startX", 0x8002B92C, 0x2402, "addiu v0,zero,-0x94"),
        new ExeConstant("load.v", 0x8002B938, 0x3402, "ori v0,zero,0x10"),
        // The white text of the chosen value, drawn over its box.
        new ExeConstant("musicChoice.u", 0x8002B694, 0x3402, "ori v0,zero,0x58"),
        new ExeConstant("musicChoice.width", 0x8002B6B4, 0x3402, "ori v0,zero,0x50"),
        new ExeConstant("stereoChoice.v", 0x80031B1C, 0x3402, "ori v0,zero,0xd0"),
        new ExeConstant("monoChoice.v", 0x80031B20, 0x3402, "ori v0,zero,0xe0"),
        new ExeConstant("difficultyChoice.v", 0x80031B4C, 0x2463, "addiu v1,v1,0x30"),
        new ExeConstant("playerChoice.v", 0x8002B838, 0x3402, "ori v0,zero,0xf0"),
        new ExeConstant("playerChoice.width", 0x8002B844, 0x3402, "ori v0,zero,0x20"),
        new ExeConstant("saveLoadChoice.u", 0x8002B8F8, 0x3402, "ori v0,zero,0xc0"),
        new ExeConstant("saveLoadChoice.width", 0x8002B908, 0x3403, "ori v1,zero,0x38"),
        // RunOptionsScreen @ 0x800315C0: where the chosen value is.
        new ExeConstant("stereoChoice.x", 0x80031B0C, 0x2402, "addiu v0,zero,-0x20"),
        new ExeConstant("monoChoice.x", 0x80031B10, 0x3402, "ori v0,zero,0x3c"),
        new ExeConstant("player1Choice.x", 0x80031B60, 0x2403, "addiu v1,zero,-0x20"),
        new ExeConstant("player2Choice.x", 0x80031B6C, 0x3403, "ori v1,zero,0x1c"),
        new ExeConstant("saveChoice.x", 0x80031B70, 0x2404, "addiu a0,zero,-0x28"),
        new ExeConstant("loadChoice.x", 0x80031B88, 0x3404, "ori a0,zero,0x14"),
        // The entrance of BuildOptionsScreen: one counter, first the rise of the title and the labels, then the slide of the values.
        new ExeConstant("entrance.counterStep", 0x8002BC7C, 0x2673, "addiu s3,s3,0x4"),
        new ExeConstant("entrance.riseEnd", 0x8002B9F8, 0x2A62, "slti v0,s3,0x29"),
        new ExeConstant("entrance.end", 0x8002BC80, 0x2A62, "slti v0,s3,0x80"),
        new ExeConstant("entrance.slideStep", 0x8002BC10, 0x2442, "addiu v0,v0,0x8"),
        // Doubles of the rise, y = start - n * step + pivot: the high word, and the low word when it is not zero.
        new ExeConstant("rise.start.hi", 0x8002BA44, 0x3C05, "lui a1,0x405e"),
        new ExeConstant("rise.titlePivot.hi", 0x8002BA58, 0x3C07, "lui a3,0x4030"),
        new ExeConstant("rise.labelPivot.hi", 0x8002B91C, 0x3C17, "lui s7,0x4020"),
        new ExeConstant("rise.titleStep.lo", 0x8002BA24, 0x3C06, "lui a2,0x6666"),
        new ExeConstant("rise.titleStep.lo2", 0x8002BA28, 0x34C6, "ori a2,a2,0x6666"),
        new ExeConstant("rise.titleStep.hi", 0x8002BA2C, 0x3C07, "lui a3,0x4036"),
        new ExeConstant("rise.titleStep.hi2", 0x8002BA30, 0x34E7, "ori a3,a3,0x6666"),
        new ExeConstant("rise.musicStep.lo", 0x8002BA74, 0x3C06, "lui a2,0x9999"),
        new ExeConstant("rise.musicStep.lo2", 0x8002BA78, 0x34C6, "ori a2,a2,0x999a"),
        new ExeConstant("rise.musicStep.hi", 0x8002BA7C, 0x3C07, "lui a3,0x4031"),
        new ExeConstant("rise.musicStep.hi2", 0x8002BA80, 0x34E7, "ori a3,a3,0x9999"),
        new ExeConstant("rise.difficultyStep.lo", 0x8002BAC8, 0x3C06, "lui a2,0xcccc"),
        new ExeConstant("rise.difficultyStep.lo2", 0x8002BACC, 0x34C6, "ori a2,a2,0xcccd"),
        new ExeConstant("rise.difficultyStep.hi", 0x8002BAD0, 0x3C07, "lui a3,0x402c"),
        new ExeConstant("rise.difficultyStep.hi2", 0x8002BAD4, 0x34E7, "ori a3,a3,0xcccc"),
        new ExeConstant("rise.buttonsStep.lo", 0x8002BB1C, 0x3C06, "lui a2,0x6666"),
        new ExeConstant("rise.buttonsStep.lo2", 0x8002BB20, 0x34C6, "ori a2,a2,0x6666"),
        new ExeConstant("rise.buttonsStep.hi", 0x8002BB24, 0x3C07, "lui a3,0x4026"),
        new ExeConstant("rise.buttonsStep.hi2", 0x8002BB28, 0x34E7, "ori a3,a3,0x6666"),
        // Where the entrance shows a value that slides in, and the width of the title and the labels on its first image, over 0x1000.
        new ExeConstant("entrance.showFrom", 0x8002BC20, 0x2842, "slti v0,v0,-0x80"),
        new ExeConstant("entrance.scaleStart", 0x8002BBD0, 0x2442, "addiu v0,v0,0xe66"),
        // UnwindOptionsScreen @ 0x8002BCBC, the exit: one counter down to 0, first the values to the left, then the title and the labels.
        new ExeConstant("exit.counterStart", 0x8002BCC4, 0x3416, "ori s6,zero,0x80"),
        new ExeConstant("exit.counterStep", 0x8002C008, 0x26D6, "addiu s6,s6,-0x4"),
        new ExeConstant("exit.fallBelow", 0x8002BD70, 0x2AC2, "slti v0,s6,0x28"),
        new ExeConstant("exit.slideStep", 0x8002BD98, 0x2442, "addiu v0,v0,-0x8"),
        new ExeConstant("exit.hideBelow", 0x8002BDA8, 0x2842, "slti v0,v0,-0x7f"),
        new ExeConstant("exit.scaleStart", 0x8002BFB8, 0x2442, "addiu v0,v0,0xe66"),
        // Doubles of the exit: y = start - n * step + pivot for the title, y = start + n * step + pivot for the labels.
        new ExeConstant("fall.titleStart.hi", 0x8002BE24, 0x3C05, "lui a1,0x405e"),
        new ExeConstant("fall.titlePivot.hi", 0x8002BE38, 0x3C07, "lui a3,0x4030"),
        new ExeConstant("fall.labelStart.hi", 0x8002BE70, 0x3C11, "lui s1,0xc061"),
        new ExeConstant("fall.labelPivot.hi", 0x8002BE8C, 0x3C07, "lui a3,0x4020"),
        new ExeConstant("fall.titleStep.lo", 0x8002BE04, 0x3C06, "lui a2,0x6666"),
        new ExeConstant("fall.titleStep.lo2", 0x8002BE08, 0x34C6, "ori a2,a2,0x6666"),
        new ExeConstant("fall.titleStep.hi", 0x8002BE0C, 0x3C07, "lui a3,0x4036"),
        new ExeConstant("fall.titleStep.hi2", 0x8002BE10, 0x34E7, "ori a3,a3,0x6666"),
        new ExeConstant("fall.musicStep.hi", 0x8002BE58, 0x3C07, "lui a3,0x4020"),
        new ExeConstant("fall.difficultyStep.lo", 0x8002BEA8, 0x3C06, "lui a2,0x6666"),
        new ExeConstant("fall.difficultyStep.lo2", 0x8002BEAC, 0x34C6, "ori a2,a2,0x6666"),
        new ExeConstant("fall.difficultyStep.hi", 0x8002BEB0, 0x3C07, "lui a3,0x4026"),
        new ExeConstant("fall.difficultyStep.hi2", 0x8002BEB4, 0x34E7, "ori a3,a3,0x6666"),
        new ExeConstant("fall.buttonsStep.lo", 0x8002BEFC, 0x3C06, "lui a2,0x70a3"),
        new ExeConstant("fall.buttonsStep.lo2", 0x8002BF00, 0x34C6, "ori a2,a2,0xd70a"),
        new ExeConstant("fall.buttonsStep.hi", 0x8002BF04, 0x3C07, "lui a3,0x3ff7"),
        new ExeConstant("fall.buttonsStep.hi2", 0x8002BF08, 0x34E7, "ori a3,a3,0xa3d"),
        new ExeConstant("fall.saveLoadStep.lo", 0x8002BF50, 0x3C06, "lui a2,0xc28f"),
        new ExeConstant("fall.saveLoadStep.lo2", 0x8002BF54, 0x34C6, "ori a2,a2,0x5c29"),
        new ExeConstant("fall.saveLoadStep.hi", 0x8002BF58, 0x3C07, "lui a3,0x3ffc"),
        new ExeConstant("fall.saveLoadStep.hi2", 0x8002BF5C, 0x34E7, "ori a3,a3,0x28f5"),
        // RunOptionsScreen: a held direction repeats after repeatDelay turns, then every k turns, where k divides by the constant repeatDivisor >> 33.
        new ExeConstant("input.repeatDelay", 0x800316AC, 0x2842, "slti v0,v0,0xd"),
        new ExeConstant("input.repeatDivisor.hi", 0x80031A5C, 0x3C02, "lui v0,0x6666"),
        new ExeConstant("input.repeatDivisor.lo", 0x80031A60, 0x3442, "ori v0,v0,0x6667"),
        new ExeConstant("input.submitMask", 0x800319A4, 0x3042, "andi v0,v0,0x20"),
        new ExeConstant("input.cancelMask", 0x80031A44, 0x3042, "andi v0,v0,0x40"),
        // BuildButtonConfigScreen @ 0x8002C048: the eleven button rows. The entrance opens them from the middle to first + n * spacing + offset.
        new ExeConstant("buttonRow.x", 0x8002C104, 0x2402, "addiu v0,zero,-0x11"),
        new ExeConstant("buttonRow.width", 0x8002C150, 0x3402, "ori v0,zero,0x70"),
        new ExeConstant("buttonRow.pivotX", 0x8002C178, 0x3402, "ori v0,zero,0x6f"),
        new ExeConstant("buttonRow.pivotY", 0x8002C18C, 0x3402, "ori v0,zero,0x8"),
        new ExeConstant("buttonRow.firstActionV", 0x8002C13C, 0x2442, "addiu v0,v0,0x20"),
        new ExeConstant("buttonRow.firstY", 0x8002C3AC, 0x2414, "addiu s4,zero,-0x54"),
        new ExeConstant("buttonRow.spacing", 0x8002C3E8, 0x2694, "addiu s4,s4,0x11"),
        new ExeConstant("buttonRow.offsetY.hi", 0x8002C414, 0x3C07, "lui a3,0x4020"),
        new ExeConstant("buttonHeader.y", 0x8002C530, 0x2402, "addiu v0,zero,-0x60"),
        new ExeConstant("buttonPlayer.x", 0x8002C200, 0x3402, "ori v0,zero,0x34"),
        new ExeConstant("buttonPlayer.y", 0x8002C20C, 0x2402, "addiu v0,zero,-0x20"),
        new ExeConstant("buttonPlayer.u", 0x8002C218, 0x3402, "ori v0,zero,0xc0"),
        new ExeConstant("buttonPlayer.firstV", 0x8002C228, 0x2442, "addiu v0,v0,0x60"),
        new ExeConstant("buttonPlayer.width", 0x8002C234, 0x3402, "ori v0,zero,0x38"),
        // The picture of the gamepad.
        new ExeConstant("gamepad.tpage", 0x8002C268, 0x3402, "ori v0,zero,0x1d"),
        new ExeConstant("gamepad.x", 0x8002C26C, 0x3403, "ori v1,zero,0x50"),
        new ExeConstant("gamepad.y", 0x8002C278, 0x3402, "ori v0,zero,0x18"),
        new ExeConstant("gamepad.v", 0x8002C284, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("gamepad.width", 0x8002C290, 0x3402, "ori v0,zero,0x80"),
        new ExeConstant("gamepad.height", 0x8002C26C, 0x3403, "ori v1,zero,0x50"),
        new ExeConstant("gamepad.clutX", 0x8002C29C, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("gamepad.clutY", 0x8002C2A8, 0x3402, "ori v0,zero,0x1f1"),
        new ExeConstant("gamepad.pivotX", 0x8002C2B4, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("gamepad.pivotY", 0x8002C2C0, 0x3402, "ori v0,zero,0x28"),
        new ExeConstant("gamepad.attributeHigh", 0x8002C2E0, 0x3C02, "lui v0,0x100"),
        // FUN_80028B38: the line under a row, then the line from its elbow to the button of the picture.
        new ExeConstant("leader.startX", 0x800294D4, 0x2402, "addiu v0,zero,-0x80"),
        new ExeConstant("leader.elbowX", 0x80029508, 0x2402, "addiu v0,zero,-0x10"),
        new ExeConstant("leader.firstY", 0x80029500, 0x2442, "addiu v0,v0,-0x44"),
        // PadMaskToButtonIndex @ 0x800343A4: the row of the sheet of each action, by button mask. Mask 0x4000 gives row 0.
        new ExeConstant("actionMask.4", 0x800343A4, 0x3402, "ori v0,zero,0x20"),
        new ExeConstant("actionMask.8", 0x800343B4, 0x3402, "ori v0,zero,0x4"),
        new ExeConstant("actionMask.9", 0x800343C4, 0x3402, "ori v0,zero,0x1"),
        new ExeConstant("actionMask.7", 0x800343CC, 0x3402, "ori v0,zero,0x2"),
        new ExeConstant("actionMask.5", 0x800343E0, 0x3402, "ori v0,zero,0x8"),
        new ExeConstant("actionMask.6", 0x800343E8, 0x3402, "ori v0,zero,0x10"),
        new ExeConstant("actionMask.10", 0x800343FC, 0x3402, "ori v0,zero,0x100"),
        new ExeConstant("actionMask.3", 0x80034410, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("actionMask.2", 0x80034418, 0x3402, "ori v0,zero,0x80"),
        new ExeConstant("actionMask.1", 0x8003442C, 0x3402, "ori v0,zero,0x1000"),
        new ExeConstant("actionMask.0", 0x80034434, 0x3402, "ori v0,zero,0x4000"),
        new ExeConstant("actionRow.1", 0x8003444C, 0x3403, "ori v1,zero,0x1"),
        new ExeConstant("actionRow.4", 0x8003445C, 0x3403, "ori v1,zero,0x4"),
        new ExeConstant("actionRow.2", 0x80034464, 0x3403, "ori v1,zero,0x2"),
        new ExeConstant("actionRow.6", 0x8003446C, 0x3403, "ori v1,zero,0x6"),
        new ExeConstant("actionRow.3", 0x80034474, 0x3403, "ori v1,zero,0x3"),
        new ExeConstant("actionRow.8", 0x8003447C, 0x3403, "ori v1,zero,0x8"),
        new ExeConstant("actionRow.9", 0x80034484, 0x3403, "ori v1,zero,0x9"),
        new ExeConstant("actionRow.5", 0x8003448C, 0x3403, "ori v1,zero,0x5"),
        new ExeConstant("actionRow.7", 0x80034494, 0x3403, "ori v1,zero,0x7"),
        new ExeConstant("actionRow.10", 0x80034498, 0x3403, "ori v1,zero,0xa"),
        // ShowCardMessage @ 0x80027A58: the sheet of the messages. Every v moves down by vOffset.
        new ExeConstant("message.tpage", 0x80027AEC, 0x3418, "ori t8,zero,0x1f"),
        new ExeConstant("message.height", 0x80027AF0, 0x340F, "ori t7,zero,0x10"),
        new ExeConstant("message.clutX", 0x80027B50, 0x3402, "ori v0,zero,0x170"),
        new ExeConstant("message.clutY", 0x80027BA0, 0x3402, "ori v0,zero,0x1f6"),
        new ExeConstant("message.vOffset", 0x800281FC, 0x2442, "addiu v0,v0,0x80"),
        // The box that darkens the screen, when a message is shown.
        new ExeConstant("message.veilAttributeHigh", 0x8002826C, 0x3C04, "lui a0,0x4000"),
        // Messages 1 (loading) and 5 (saving): one image.
        new ExeConstant("busy.x", 0x80027C40, 0x2402, "addiu v0,zero,-0x30"),
        new ExeConstant("busy.y", 0x80027C4C, 0x2402, "addiu v0,zero,-0xc"),
        new ExeConstant("busy.loadingV", 0x80027C68, 0x3402, "ori v0,zero,0x10"),
        new ExeConstant("busy.loadingWidth", 0x80027C78, 0x3402, "ori v0,zero,0x50"),
        new ExeConstant("busy.savingWidth", 0x80027C88, 0x3402, "ori v0,zero,0x50"),
        // Message 3: no save file.
        new ExeConstant("noFile.0.x", 0x80027D48, 0x2402, "addiu v0,zero,-0x50"),
        new ExeConstant("noFile.0.y", 0x80027D54, 0x2402, "addiu v0,zero,-0x14"),
        new ExeConstant("noFile.0.width", 0x80027D64, 0x3402, "ori v0,zero,0xa8"),
        new ExeConstant("noFile.0.u", 0x80027D58, 0x3403, "ori v1,zero,0x50"),
        new ExeConstant("noFile.1.x", 0x80027D70, 0x2402, "addiu v0,zero,-0x2c"),
        new ExeConstant("noFile.1.y", 0x80027D7C, 0x2402, "addiu v0,zero,-0x4"),
        new ExeConstant("noFile.1.v", 0x80027D88, 0x3402, "ori v0,zero,0x10"),
        new ExeConstant("noFile.1.width", 0x80027D94, 0x3402, "ori v0,zero,0x58"),
        new ExeConstant("noFile.2.x", 0x80027DA0, 0x2402, "addiu v0,zero,-0x40"),
        new ExeConstant("noFile.2.y", 0x80027DAC, 0x3402, "ori v0,zero,0x14"),
        new ExeConstant("noFile.2.u", 0x80027DB8, 0x3402, "ori v0,zero,0x58"),
        new ExeConstant("noFile.2.v", 0x80027DC4, 0x3402, "ori v0,zero,0x20"),
        new ExeConstant("noFile.2.width", 0x80027DFC, 0x3402, "ori v0,zero,0x88"),
        // Messages 4 (loading failed) and 9 (saving failed). The two share every image but the first.
        new ExeConstant("failed.0.x", 0x80027E00, 0x2402, "addiu v0,zero,-0x40"),
        new ExeConstant("failed.0.y", 0x80027E0C, 0x2402, "addiu v0,zero,-0x14"),
        new ExeConstant("failed.0.loadingV", 0x80027E2C, 0x3402, "ori v0,zero,0x10"),
        new ExeConstant("failed.0.width", 0x80027E28, 0x3403, "ori v1,zero,0x38"),
        new ExeConstant("failed.1.x", 0x80027E48, 0x2402, "addiu v0,zero,-0x8"),
        new ExeConstant("failed.1.y", 0x80027E54, 0x2402, "addiu v0,zero,-0x14"),
        new ExeConstant("failed.1.v", 0x80027E58, 0x3404, "ori a0,zero,0x30"),
        new ExeConstant("failed.2.x", 0x80027E64, 0x2402, "addiu v0,zero,-0x28"),
        new ExeConstant("failed.2.y", 0x80027E70, 0x2402, "addiu v0,zero,-0x4"),
        new ExeConstant("failed.2.u", 0x80027E7C, 0x3402, "ori v0,zero,0x38"),
        new ExeConstant("failed.2.width", 0x80027E88, 0x3402, "ori v0,zero,0x40"),
        new ExeConstant("failed.3.x", 0x80027E94, 0x2402, "addiu v0,zero,-0x40"),
        new ExeConstant("failed.3.y", 0x80027EA0, 0x3402, "ori v0,zero,0x14"),
        new ExeConstant("failed.3.u", 0x80027EAC, 0x3402, "ori v0,zero,0x58"),
        new ExeConstant("failed.3.v", 0x80027EB8, 0x3402, "ori v0,zero,0x20"),
        new ExeConstant("failed.3.width", 0x80027F00, 0x3402, "ori v0,zero,0x88"),
        // The two colours of the lines, FUN_80030698: (dark,dark,bright) for one, (bright,bright,dark) for the other.
        new ExeConstant("line.bright", 0x800307A8, 0x3402, "ori v0,zero,0xff"),
        new ExeConstant("line.dark", 0x800307A4, 0x3403, "ori v1,zero,0x80"),
        // BuildButtonConfigScreen @ 0x8002C048: a counter that goes by 2, then by 4 once the rows move.
        new ExeConstant("buttonBuild.moveFrom", 0x8002C31C, 0x2BC2, "slti v0,fp,0x28"),
        new ExeConstant("buttonBuild.end", 0x8002C768, 0x2BC2, "slti v0,fp,0x5b"),
        new ExeConstant("buttonBuild.step", 0x8002C750, 0x27DE, "addiu fp,fp,0x2"),
        new ExeConstant("buttonBuild.extraStep", 0x8002C6AC, 0x27DE, "addiu fp,fp,0x2"),
        new ExeConstant("buttonBuild.headerStep", 0x8002C514, 0x2442, "addiu v0,v0,-0x9"),
        new ExeConstant("buttonBuild.titleEnd.hi", 0x8002C4C4, 0x3C05, "lui a1,0x405e"),
        new ExeConstant("buttonBuild.titlePivot.hi", 0x8002C4D8, 0x3C07, "lui a3,0x4030"),
        new ExeConstant("buttonBuild.labelEnd.hi", 0x8002C56C, 0x3C15, "lui s5,0xc061"),
        new ExeConstant("buttonBuild.labelPivot.hi", 0x8002C588, 0x3C13, "lui s3,0x4020"),
        new ExeConstant("gamepad.scaleStart", 0x8002C2CC, 0x3402, "ori v0,zero,0x88"),
        new ExeConstant("gamepad.scaleBelow", 0x8002C6C4, 0x2842, "slti v0,v0,0x1000"),
        new ExeConstant("gamepad.scaleStep", 0x8002C6DC, 0x2442, "addiu v0,v0,0x7e"),
        new ExeConstant("gamepad.turnStep", 0x8002C76C, 0x2508, "addiu t0,t0,0x574e"),
        // UnwindButtonConfigScreen @ 0x8002C7BC: the counter goes down, by 4 then by 2.
        new ExeConstant("buttonLeave.start", 0x8002C7C4, 0x3416, "ori s6,zero,0x5a"),
        new ExeConstant("buttonLeave.moveFrom", 0x8002C824, 0x2AC2, "slti v0,s6,0x28"),
        new ExeConstant("buttonLeave.step", 0x8002CBC4, 0x26D6, "addiu s6,s6,-0x2"),
        new ExeConstant("buttonLeave.extraStep", 0x8002C898, 0x26D6, "addiu s6,s6,-0x2"),
        new ExeConstant("buttonLeave.headerStep", 0x8002CA14, 0x2442, "addiu v0,v0,0x9"),
        new ExeConstant("buttonLeave.scaleStep", 0x8002CBA4, 0x2442, "addiu v0,v0,-0x7e"),
        // FUN_80028B38: the two rows of an exchange slide out for this many images, then back.
        new ExeConstant("swap.step", 0x80028DE0, 0x2442, "addiu v0,v0,0x18"),
        new ExeConstant("swap.frames", 0x80028E24, 0x2A22, "slti v0,s1,0xf"),
    };

    /// <summary>x, u and width of the chosen difficulty: three halfwords each, 8 bytes apart (RunOptionsScreen).</summary>
    public const uint DifficultyChoiceTableAddress = 0x80055A50;

    /// <summary>The place in the 14-button table of each row of the button screen (FUN_80028B38).</summary>
    public const uint ButtonOrderAddress = 0x8002062C;

    /// <summary>Where the line of each row of the button screen ends on the gamepad: x then y (FUN_80028B38).</summary>
    public const uint LeaderEndAddress = 0x80020600;

    public const int DifficultyCount = 3;
    public const int ButtonRowCount = 11;

    private readonly IReadOnlyDictionary<string, int> _values;

    private SelectExeConstants(IReadOnlyDictionary<string, int> values, PsxExeFile exe)
    {
        _values = values;
        LoadTable = UsagiBLoader.ReadLoadTable(exe);
        DifficultyChoiceX = ReadHalfwords(exe, DifficultyChoiceTableAddress, DifficultyCount);
        DifficultyChoiceU = ReadHalfwords(exe, DifficultyChoiceTableAddress + 8, DifficultyCount);
        DifficultyChoiceWidth = ReadHalfwords(exe, DifficultyChoiceTableAddress + 16, DifficultyCount);
        ButtonOrder = exe.Read(ButtonOrderAddress, ButtonRowCount).ToArray().Select(value => (int)value).ToArray();
        IReadOnlyList<int> ends = ReadHalfwords(exe, LeaderEndAddress, ButtonRowCount * 2);
        LeaderEnds = Enumerable.Range(0, ButtonRowCount).Select(row => (ends[row * 2], ends[row * 2 + 1])).ToArray();
        var actions = new Dictionary<int, int>();
        for (int i = 0; i < ButtonRowCount; i++)
        {
            int row = i == 0 ? 0 : Get($"actionRow.{i}");
            if (row is < 0 or >= ButtonRowCount || !actions.TryAdd(Get($"actionMask.{i}"), row))
                throw new InvalidDataException($"SELECT.EXE: the action {i} has the mask of another or no image (row {row}).");
        }

        ActionRowByMask = actions;
    }

    public int Get(string name) => _values[name];

    /// <summary>A constant something is divided by.</summary>
    /// <exception cref="InvalidDataException">It is 0.</exception>
    public int GetStep(string name)
        => Get(name) is var step && step != 0 ? step : throw new InvalidDataException($"SELECT.EXE: the step '{name}' is 0.");

    /// <summary>The table that describes SUB\USAGI.B.</summary>
    public IReadOnlyList<UsagiBLoadEntry> LoadTable { get; }

    public IReadOnlyList<int> DifficultyChoiceX { get; }
    public IReadOnlyList<int> DifficultyChoiceU { get; }
    public IReadOnlyList<int> DifficultyChoiceWidth { get; }

    /// <summary>For each row of the button screen, the index of its button in the 14-button table.</summary>
    public IReadOnlyList<int> ButtonOrder { get; }

    /// <summary>For each row of the button screen, the end of its line on the gamepad.</summary>
    public IReadOnlyList<(int X, int Y)> LeaderEnds { get; }

    /// <summary>The row of the sheet that holds an action's image, by the button mask that names the action.</summary>
    public IReadOnlyDictionary<int, int> ActionRowByMask { get; }

    /// <summary>How many steps of the entrance raise the title and the labels: the counter is 0, 4 ... below riseEnd.</summary>
    public int RiseStepCount => StepsBelow(Get("entrance.riseEnd"));

    /// <summary>How far the entrance slides the values to the right, once the title and the labels are in place.</summary>
    public int SlideDistance => (StepsBelow(Get("entrance.end")) - RiseStepCount) * Get("entrance.slideStep");

    /// <summary>The final y of the title's pivot. The game computes it in doubles and truncates.</summary>
    public int TitleY => RiseEndY("title", GetDouble("rise.titlePivot", isWhole: true));

    /// <summary>The final y of the pivot of the four labels, from top to bottom. The last one rises by the pivot value
    /// (8.0) each step: the game reuses the register.</summary>
    public IReadOnlyList<int> LabelY
    {
        get
        {
            double pivot = GetDouble("rise.labelPivot", isWhole: true);
            return new[]
            {
                RiseEndY("music", pivot),
                RiseEndY("difficulty", pivot),
                RiseEndY("buttons", pivot),
                RiseEndY(pivot, pivot),
            };
        }
    }

    /// <summary>The final y of the pivot of a row of the button screen: the entrance scales the rows from 0 to 1.</summary>
    public int ButtonRowY(int row)
        => Get("buttonRow.firstY") + row * Get("buttonRow.spacing") + (int)GetDouble("buttonRow.offsetY", isWhole: true);

    /// <exception cref="InvalidDataException">The file is not a PS-X EXE, an address is outside its text, or an
    /// instruction or a table differs; the message names it.</exception>
    public static SelectExeConstants Read(string selectExePath)
    {
        byte[] file = File.ReadAllBytes(selectExePath);
        return new SelectExeConstants(
            PsxExecutable.FromBytes(file, selectExePath).ReadConstants(Table), new PsxExeFile(file, selectExePath));
    }

    private int StepsBelow(int limit)
    {
        int step = GetStep("entrance.counterStep");
        return (limit + step - 1) / step;
    }

    private int RiseEndY(string stepName, double pivot) => RiseEndY(GetDouble($"rise.{stepName}Step", isWhole: false), pivot);

    private int RiseEndY(double step, double pivot)
        => (int)(GetDouble("rise.start", isWhole: true) - (RiseStepCount - 1) * step + pivot);

    /// <summary>A double the code loads as two words; <paramref name="isWhole"/>: only the high half of the high word is not 0.</summary>
    internal double GetDouble(string name, bool isWhole)
    {
        ulong bits = (ulong)Get(name + ".hi") << 48;
        if (!isWhole)
            bits |= (ulong)Get(name + ".hi2") << 32 | (ulong)Get(name + ".lo") << 16 | (uint)Get(name + ".lo2");

        return BitConverter.UInt64BitsToDouble(bits);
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
