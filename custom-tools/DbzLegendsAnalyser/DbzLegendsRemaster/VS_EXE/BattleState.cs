namespace DbzLegendsRemaster.VS_EXE;

// THE SHAPE OF A BATTLE — the offsets and shared globals every tranche-2 slice reads, declared once,
// before any of them is written.
//
// This file exists because of what tranche 1 cost. Six agents wrote six opcode families in
// parallel, and each redeclared the VM's shared globals for itself: twelve symbols duplicated,
// seven with divergent types, one of them existing four times — twice as a PSX address and twice as
// a managed array. It all compiled, and on the console there is one of each, so one family would
// write and another read its own copy and see nothing. Fixing it afterwards took two more passes
// and turned up two further instances nobody had listed.
//
// The lesson was that splitting by BEHAVIOUR is the right axis for code and the wrong one for
// STATE. So the state is settled here first, and the behaviour slices take it as given.
//
// Nothing in this file is a struct declaration. The mandate keeps the original's memory layout
// intact, so a fighter is 0x240 bytes of PSX memory reached through PsxRam at the offsets below —
// not a C# object with fields. These constants only give those offsets names where the evidence
// closes one.
internal static class BattleState
{
    // =====================================================================================
    // THE BATTLE CONTEXT — 0x3034 bytes
    // =====================================================================================
    // Created by main as a task workspace: CreateTask(LAB_80055E3C, 0x51, 9, 0x3034, 0,
    // g_TaskListTail[9]). List 9 runs before list 10, so the manager has moved before any fighter
    // does, inside one frame.

    internal const int BattleContextSize = 0x3034;

    // =====================================================================================
    // LA TETE DU CONTEXTE — ferme apres coup, par deux surfaces ecrites en parallele
    // =====================================================================================
    // Ces quatre champs n'etaient pas dans ce fichier quand les tranches 2 ont ete lancees, et
    // TROIS fichiers ont fini par les epeler en hexadecimal brut. BattleManager et BattleScene les
    // ont tous deux signales vers le haut plutot que de les nommer chacun de son cote, ce qui est
    // exactement ce que la regle de propriete demande a une tranche qui ne possede pas ce fichier.

    // GHIDRA: battleContext + 0x00 (VS.EXE)
    // LE MOT D'ETAT du gestionnaire, valeurs 0..3. Le repartiteur entier de LAB_80055e3c est
    // `**(ushort **)(DAT_8008d16c + 8)`; `sh v1,0x0(s0)` @ 0x80055F38 y ecrit 1 et `sh v0,0x0(s1)`
    // @ 0x80057A24 y ecrit 3.
    //
    // THE WRITER OF 2 HAS BEEN FOUND, and this note used to say there was none. It is
    // RunBattleManagerFrame, at `sh v1,0x0(s2)` @ 0x8005AE04, gated behind a FULL-TEAM WIPE -- every slot of
    // one team dead -- which is why inspecting the four dispatcher bodies never turned it up. The
    // old wording, "AUCUN des quatre corps n'y ecrit 2", was a claim about the code that had been
    // READ, written as a claim about the game; this port has now made that mistake five times, and
    // it is the same shape every time.
    internal const int CtxState = 0x00;

    // GHIDRA: battleContext + 0x10 (VS.EXE)
    // LE MOT DE DRAPEAUX, dix-huit bits utilises, et le mot le plus partage du contexte: quatre
    // fonctions de trois fichiers le lisent. FighterTask le lit deja (sa phase 8 teste 0x100000),
    // AnimVmInterpreter aussi (bit 3), et BattleScene en fait un selecteur de mode entier.
    internal const int CtxFlags = 0x10;

    // GHIDRA: battleContext + 0x14, + 0x16 (VS.EXE)
    // LES DEUX CURSEURS DE CRENEAU ACTIF, UN PAR EQUIPE — et c'est une correction.
    // FighterTask.cs disait en PARTIAL que « le role que nomment ctx+0x14 et ctx+0x16 n'est pas
    // ferme par cette fonction », ce qui etait vrai de cette fonction-la. BattleManager le ferme:
    // 0x80057064..0x8005769C ne deplace +0x14 que dans les creneaux 0..5 et +0x16 que dans 6..11,
    // et 0x8005769C balaye les cibles mortes de l'equipe 0..2 vers +0x16 et celles de 6..8 vers
    // +0x14. Ce ne sont pas deux roles d'une meme chose: c'est un curseur par equipe.
    internal const int CtxActingSlotTeamA = 0x14;

    internal const int CtxActingSlotTeamB = 0x16;

    // GHIDRA: battleContext + 0x20 (VS.EXE)
    // TWELVE PER-SLOT SUB-RECORDS OF 0x1C0 BYTES, and this one is closed by ARITHMETIC rather than
    // by reading a meaning into it.
    //
    // RunBattleManagerFrame sets `puVar20 = ctx + 0x20` once, before its top gate (`addiu s5,s2,0x20`), and
    // then walks it with a stride of 0xE0 HALFWORDS -- 0x1C0 bytes -- twelve times. The closure is
    // that 0x20 + 12 * 0x1C0 = 0x20 + 0x1500 = 0x1520, which lands exactly on CtxFighterSlots
    // below. The array fills the whole previously-unclaimed gap between the acting-slot cursors and
    // the fighter-slot pointers, with nothing left over. An off-by-one stride or count would not
    // land on a named field.
    //
    // THIS IS THE BASE THREE OTHER FUNCTIONS WERE MISSING. BattleManager's note on FUN_80057a7c
    // says its param_1 "is a per-slot sub-record the caller reaches by an offset the still-blocked
    // caller doesn't expose"; FUN_80058120 works on the same record; BuildSlotDigitQuads's own first
    // statement, `ctx + slot * 0x1C0 + 0x20`, independently derives the record it draws from. All
    // three were describing this array from the inside without being able to name where it starts.
    //
    // THE `+ 0x20` IN THAT EXPRESSION IS THIS CONSTANT, NOT A FIELD. `ctx + slot * 0x1C0 + 0x20` is
    // the BASE of sub-record `slot` -- the array starts at ctx + 0x20 -- and says nothing about the
    // halfword at offset +0x20 INSIDE the record (SubRecordMoveTarget below). An earlier revision
    // conflated the two and named that field after the digits BuildSlotDigitQuads draws, which it
    // actually reads from +0x0A and +0x26 of the record.
    internal const int CtxSlotSubRecords = 0x20;

    internal const int CtxSlotSubRecordStride = 0x1C0;

    // Sub-record fields, only where the code PROVES the offset. Meanings are deliberately not
    // asserted -- these are positions, and the bits below are recorded as observations at their
    // sites rather than given names here.
    //   +0x00  a flags halfword. RunBattleManagerFrame sets bit 0x08 on the acting slot and clears it on
    //          every other slot of the same team; bit 0x80 selects which slots get an ordinal at
    //          +0x14; bit 0x200 is cleared alongside CtxSlotRecords bit 0x1000.
    //   +0x14  a halfword written three ways in one call: the literal 5 for slots 0..5 and 9 for
    //          slots 6..11, then overwritten with a sequential 0,1,2 (restarting at 6 for the
    //          second team) for at most three slots per team, acting slot first.
    //   +0x20  a halfword, paired with +0x22: the TARGET of the slot's move, whose start is
    //          +0x18/+0x1A. FUN_800594b4 seeds +0x20/+0x22 equal to +0x18/+0x1A (the same team row,
    //          DAT_80083e30 or DAT_80083e40); RunBattleManagerFrame at 0x8005AF64 reloads them from
    //          DAT_80083e1c/1e[SubRecordOrdinal] (4-byte stride) whenever +0x14 differs from its
    //          +0x12 shadow, and zeroes the step at +0x16; FUN_80057a7c writes
    //          +0x18 + (+0x20 - +0x18) * +0x16 / 8 into +0x1C, and the +0x1A/+0x22 twin into +0x1E.
    //          Named from that arithmetic only; the Ghidra field (SlotHudRecord.field_20) stays
    //          neutral. It is NOT the value BuildSlotDigitQuads draws -- see CtxSlotSubRecords above.
    internal const int SubRecordFlags = 0x00;

    internal const int SubRecordOrdinal = 0x14;

    internal const int SubRecordMoveTarget = 0x20;

    // GHIDRA: battleContext + 0x1520 (VS.EXE)
    // TWELVE fighter slots, four bytes each — but only six ever hold a fighter. FUN_800511A8
    // @ 0x800511A8 fills them in one straight run and the pattern is the whole match format:
    //     FUN_800512CC(ctx, 0, 0) -> +0x1520      FUN_800512CC(ctx, 3, 6) -> +0x1538
    //     FUN_800512CC(ctx, 1, 1) -> +0x1524      FUN_800512CC(ctx, 4, 7) -> +0x153C
    //     FUN_800512CC(ctx, 2, 2) -> +0x1528      FUN_800512CC(ctx, 5, 8) -> +0x1540
    //     +0x152C, +0x1530, +0x1534 = 0           +0x1544, +0x1548, +0x154C = 0
    // Fighter indices 0..5; SLOT indices 0,1,2 and 6,7,8. Three against three, with the two teams
    // six slots apart and the gaps written zero rather than left alone.
    internal const int CtxFighterSlots = 0x1520;

    internal const int CtxFighterSlotCount = 12;

    // GHIDRA: battleContext + 0x15B0 (VS.EXE)
    // Per-slot records of 0x14 bytes.
    internal const int CtxSlotRecords = 0x15B0;

    internal const int CtxSlotRecordStride = 0x14;

    // GHIDRA: battleContext + 0x15B4 (VS.EXE)
    // The ki gauge, capped at 16000.
    internal const int CtxKiGauge = 0x15B4;

    internal const int CtxKiGaugeCap = 16000;

    // GHIDRA: battleContext + 0x15B8 (VS.EXE)
    // What this slot contributes to the central gauge.
    internal const int CtxGaugeContribution = 0x15B8;

    // GHIDRA: battleContext + 0x15C0 (VS.EXE)
    // The current target's index.
    internal const int CtxTargetIndex = 0x15C0;

    // GHIDRA: battleContext + 0x302C (VS.EXE)
    // BattleContext.gaugeBalance: RunBattleRound adds the six team-A gaugeContribution values, subtracts
    // the six team-B ones, and clamps the result to +/-30000. One more int follows at +0x3030, the
    // last field of the 0x3034 bytes the task reserves.
    // GHIDRA: battleContext + 0x2D60 (VS.EXE)
    // THE END-OF-ROUND REQUEST WORD, a full 32-bit field, filled by one function and drained by the
    // same call that reads it. BattleManager already documented this offset from the CALLER's side
    // -- "zeroed when the match is armed, later OR'd with 3" -- and RunBattleManagerFrame shows the other
    // half: bit 0 runs the team-A tally, bit 1 the team-B tally, bit 2 gates the win/loss compute
    // and is cleared unconditionally at its end, bits 0x8/0x10/0x20/0x40/0x80 carry that compute's
    // outcome, and bits 0x100/0x180 gate the call to FUN_80026d98 and are cleared right after it
    // runs. Nothing survives the call that set it.
    internal const int CtxRoundRequest = 0x2D60;

    // GHIDRA: battleContext + 0x2DC4 .. + 0x2DCA (VS.EXE)
    // THE TALLY ICON, four halfwords that drive one small numeric HUD element. Each is named from
    // what the code does to it, not from what it might mean on screen:
    //   +0x2DC4  the running maximum found by scanning the twelve slots; compared > 9 at the end to
    //            decide whether a second digit primitive is submitted.
    //   +0x2DC6  set to 0x40 whenever a new maximum is found, decremented by one per call, and
    //            reaching zero is what advances the state below.
    //   +0x2DC8  an even phase counter, tested against 0, 4 and 0x10, stepped by +-2, and split at
    //            threshold 9 to pick which half of the keyframe table an interpolation reads.
    //   +0x2DCA  the state selector: bit 2 gates the whole animation, bit 1 selects the instant
    //            show, bit 0 selects growing, bit 3 (only when bit 0 is clear) selects shrinking.
    internal const int CtxTallyValue = 0x2DC4;

    internal const int CtxTallyHold = 0x2DC6;

    internal const int CtxTallyPhase = 0x2DC8;

    internal const int CtxTallyState = 0x2DCA;

    internal const int CtxCentralGauge = 0x302C;

    internal const int CtxCentralGaugeLimit = 30000;

    // =====================================================================================
    // A FIGHTER — 0x240 bytes
    // =====================================================================================
    // Created by FUN_800512CC @ 0x800512CC as a task workspace:
    // CreateTask(LAB_80050AE4, 0, 10, 0x240, 1, g_TaskListTail[10]). Every offset below is written
    // by that function's own prologue, which is why they are closed and the rest of the 0x240 is
    // not.

    internal const int FighterSize = 0x240;

    // GHIDRA: fighter + 0x0C .. + 0x7C (VS.EXE)
    // A table of SELF-POINTERS: the creator stores addresses of the fighter's own sub-blocks into
    // its head, so later code can reach them without knowing the offsets.
    //     +0x0C -> +0x10      +0x10 -> +0x114     +0x14 -> +0x11C
    //     +0x18 -> +0x114     +0x1C -> +0x80      +0x20 -> +0xD0      +0x24 -> +0xB0
    // +0x10 and +0x18 both point at +0x114; that is the original's, not a transcription slip.
    //
    // CORRECTED: this comment first said the table was those seven entries and stopped at +0x24.
    // It runs to +0x7C — TWENTY-SIX stores, the last being `sw a0, 0x7c(v0)` @ 0x800516DC — and
    // leaves exactly three words of the span alone: +0x50, +0x60, +0x6C. Two of the twenty-six do
    // not point into the workspace the way the rest do: +0x34 takes the fighter's own base, and
    // +0x64 takes the TASK NODE, which is the node's third resting place after +0xAC and +0x104.
    // The seven named above were not wrong, the extent was.
    internal const int FighterSelfPointers = 0x0C;

    internal const int FighterSelfPointersEnd = 0x7C;

    // GHIDRA: fighter + 0x80, + 0xB0, + 0xD0 (VS.EXE)
    // The three sub-blocks the self-pointer table addresses. +0xB0 is FighterBoundsMin below;
    // it had a second name here, which is one offset with two spellings and exactly the kind of
    // fork this file exists to stop.
    internal const int FighterBlock80 = 0x80;

    internal const int FighterBlockD0 = 0xD0;

    // GHIDRA: fighter + 0xAC, + 0x104 (VS.EXE)
    // +0xAC is FighterRecord.opponentTaskNode: CreateFighterTask seeds it with the fighter's own node,
    // and UpdateFighter rewrites it EVERY FRAME from SelectOpponentTask (own node again when that
    // returns null). +0x104 is ownTaskNode and is never rewritten. The constant names below predate
    // that reading and are kept only because every call site spells them.
    internal const int FighterTaskNode = 0xAC;

    internal const int FighterTaskNodeAlias = 0x104;

    // GHIDRA: fighter + 0xF0 (VS.EXE)
    // Back-pointer to the battle context that created it.
    internal const int FighterBattleContext = 0xF0;

    // GHIDRA: fighter + 0x173 (VS.EXE)
    // Its SLOT index — 0, 1, 2, 6, 7 or 8 — not its fighter index. One byte, written `sb`.
    internal const int FighterSlotIndex = 0x173;

    // GHIDRA: fighter + 0x160 (VS.EXE)
    // Its FIGHTER index — 0, 1, 2, 3, 4, 5. A halfword, written `sh v1, 0x160(v0)` @ 0x800516EC
    // from FUN_800512CC's second argument, and the self-pointer at +0x68 addresses it.
    //
    // THIS IS NOT THE SLOT INDEX ABOVE, and the two agree only for the first three fighters. The
    // creator is called (0,0) (1,1) (2,2) (3,6) (4,7) (5,8), so fighters 3, 4 and 5 carry index
    // 3/4/5 here and slot 6/7/8 at +0x173. Confusing the two is precisely the mistake this file
    // exists to prevent, which is why both are named rather than one being left raw.
    internal const int FighterIndex = 0x160;

    // GHIDRA: fighter + 0x114 .. + 0x120, + 0x154, + 0x164 .. + 0x168 (VS.EXE)
    // The halfwords the creator explicitly zeroes.
    internal const int FighterZeroedFrom114 = 0x114;

    // =====================================================================================
    // THE TWO PAD HISTORY RINGS, AND THE FACE-BUTTON SELECTOR BEHIND THEM
    // =====================================================================================
    // GHIDRA: fighter + 0x180 (VS.EXE)
    // Twenty words. PushFighterPadHistory @ 0x80047CF8 shifts entries 0x13..1 up by one
    // (`ring[i] = ring[i-1]` written by the original as `+0x180 + i*4 <- +0x17c + i*4`) and then
    // stores this frame's REMAPPED pad state word at index 0. The value stored is
    // `(&DAT_8008d3b8)[port]` -- PadInput.DAT_8008d3b8 / DAT_8008d3bc, the output of
    // ProcessPadInput's fourteen-entry remap loop -- so these are the game's LOGICAL button bits,
    // not raw hardware bits. They coincide only while the player has not reconfigured the pad,
    // because SELECT.EXE seeds the remap tables at 0x801FF020 / 0x801FF03C with the identity.
    //
    // Index 0 is this frame, index 1 the frame before, and so on. Every input recogniser in
    // FighterInput.cs reads the two rings by that convention and none of them looks past index 8.
    internal const int FighterPadStateHistory = 0x180;

    // GHIDRA: fighter + 0x1D0 (VS.EXE)
    // Twenty words, the RISING EDGES of the same remapped word: `(&DAT_8008d3ac)[port]`, i.e.
    // PadInput.DAT_8008d3ac / DAT_8008d3b0. Shifted by the same loop in the same function, same
    // newest-at-index-0 convention.
    //
    // FighterAction.cs's own header note used to describe this address as "a fighter's own
    // command/attack-slot buffer -- confirmed only by the arithmetic that locates it". That is
    // now closed: PushFighterPadHistory is the only writer, and what it writes is the pad.
    internal const int FighterPadEdgeHistory = 0x1D0;

    // The length of both rings. 0x180 + 20*4 = 0x1D0 and 0x1D0 + 20*4 = 0x220, so the two rings
    // are exactly adjacent and the second ends where FighterRepeatedFaceButton begins.
    internal const int FighterPadHistoryLength = 20;

    // GHIDRA: fighter + 0x220 (VS.EXE)
    // One word, always 0 or exactly one of 0x1000 / 0x2000 / 0x4000 / 0x8000 -- a single
    // face-button bit of the remapped word. Two writers, both in FighterInput.cs and both
    // recognising the SAME face button pressed twice inside a short window of
    // FighterPadEdgeHistory: MatchRepeatedFaceButton @ 0x80048C20 (whose result
    // DecodeCommandFlagsClear stores here) and MatchStateGatedRepeatedFace @ 0x80049008 (which
    // writes through the `param_1 + 0x220` pointer DecodeCommandFlags7F00 hands it).
    //
    // Read by FighterCombat.EnterFighterState1C and FighterAction.UpdateFighterState1C, which both switch on it
    // to pick a knockback direction triple at +0xC8/+0xCA/+0xCC. Both of those already carried a
    // "raw literal; no BattleState name covers +0x220" note; this constant is that name.
    internal const int FighterRepeatedFaceButton = 0x220;

    // =====================================================================================
    // THE PLACEMENT SET, AND THE CROSS-OVERLAY WORD THAT PICKS IT
    // =====================================================================================
    // FUN_800512CC branches on DAT_801FF100 and writes one of two triples into +0xB0..+0xBC:
    //
    //            DAT_801FF100 == 1            otherwise        signed
    //   +0xB0    0xB1E0                       0xFE20            min X: -20000 / -480
    //   +0xB2    0xF448                       0xFD00            min Y:  -3000 / -768
    //   +0xB4    0xB1E0                       0xFE20            min Z: -20000 / -480
    //   +0xB8    20000                        0x1E0             max X:  20000 /  480
    //   +0xBA    0x78                         0x78              max Y:    120 /  120
    //   +0xBC    20000                        0x1E0             max Z:  20000 /  480
    //
    // DAT_801FF100 IS THE HANDOVER WORD SELECT.EXE WRITES. The reconnaissance closed that it is a
    // mode-and-result word, not a character id — three values in on entry, 3/4/5 written back on
    // exit — and the six character ids live behind it at 0x801FF102..0x801FF10C. So the mode
    // SELECT.EXE hands over decides where the fighters stand. Both halves of that contract are now
    // visible from both sides.
    //
    // It is read through SharedHighRam, which already models the 0x801FF000 block for every
    // overlay: this file does not redeclare it.
    // CORRECTED, AND THE CORRECTION IS MINE TO OWN. These were first named FighterPlacementRot and
    // FighterPlacementScale, on nothing better than their neighbours and the fact that a fighter has
    // to be placed somewhere. The fighter task reads them as the two corners of an AXIS-ALIGNED BOX
    // it clamps the position triple into, one comparison per axis, and the values agree: the default
    // set spans (-480, -768, -480) to (480, 120, 480), and the DAT_801FF100 == 1 set spans
    // (-20000, -3000, -20000) to (20000, 120, 20000) — a wider arena, same floor height.
    // Nothing rotates and nothing scales. Rule 11: a speculative name that hides an unknown is worse
    // than a raw one, and this pair had been hiding a clamp box.
    //
    // The slice that found it reported it upward instead of renaming, which is what the ownership
    // rule asks of a slice that does not own this file.
    internal const int FighterBoundsMin = 0xB0;

    internal const int FighterBoundsMax = 0xB8;

    // =====================================================================================
    // THE TASK ENTRY POINTS
    // =====================================================================================
    // Raw PSX addresses, because CreateTask stores them verbatim in the node at +0x04 — a node
    // built by this port compares byte for byte with one read out of PCSX-Redux.

    // GHIDRA: LAB_80055e3c @ 0x80055E3C (VS.EXE)
    // The battle manager's task callback. Task id 0x51, list 9.
    internal const int BattleManagerEntry = unchecked((int)0x80055E3C);

    // GHIDRA: LAB_80050ae4 @ 0x80050AE4 (VS.EXE)
    // A fighter's task callback. Task id 0, list 10, one per fighter, six live at once.
    internal const int FighterEntry = unchecked((int)0x80050AE4);

    // GHIDRA: FUN_800511a8 @ 0x800511A8 (VS.EXE)
    internal const int CreateAllFightersAddress = unchecked((int)0x800511A8);

    // GHIDRA: FUN_800512cc @ 0x800512CC (VS.EXE)
    internal const int CreateFighterAddress = unchecked((int)0x800512CC);
}
