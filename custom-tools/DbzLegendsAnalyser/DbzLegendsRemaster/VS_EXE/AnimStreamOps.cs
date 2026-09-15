using PsxSdkMonogame;

namespace DbzLegendsRemaster.VS_EXE;

// THE ANIMATION STREAM OPCODES — the twenty handlers StepAnimStream (VS_EXE/FighterCombat.cs) reaches
// through the function-pointer table at 0x80083C10, entries 0..19 (entries 20..25 are natives, and
// the words after them are zero). DispatchHitStreamRecord, next to StepAnimStream, performs the call.
//
// Ghidra gives all twenty one prototype, `void (byte *payload, AnimStreamHeader *stream,
// ushort **restartPtr)`, and StepAnimStream's `jalr` at 0x80053A64 passes exactly that: a0 is the
// record's payload (the cursor just past its 6-byte header), a1 is the stream, a2 is &local_18, the
// cursor snapshot StepAnimStream restores at the end. The port passes the stream as its PSX address
// and restartPtr as the same int[] StepAnimStream owns.
//
// PORTED SO FAR: entry 2 (AnimStreamOp_SelectSpriteFrame) and entry 3
// (AnimStreamOp_AdvanceSpriteFrame). The other eighteen are listed, BLOCKED, in the dispatcher.
//
// THE SPRITE ANIMATION BLOCK. Both sprite opcodes work on a 0x2C-byte block reached through a VM
// binding, `stream->vmBindings[payload[0]]`. Ghidra's type is SpriteAnimBlock
// (docs/types/DbzLegendsTypes.h), and every offset below is one of its fields:
//   +0x00 groupTable     +0x04 table_04     +0x08 delayTable     +0x0C sequenceTable
//   +0x10 table_10       +0x14 field_14     +0x18 spriteGroup    +0x1C field_1c
//   +0x20 frameDelays    +0x24 sequence     +0x28 sequenceId     +0x29 frameCount
//   +0x2A frameIndex     +0x2B delayCountdown
// A sequence starts with its frame count, followed by one byte triple per frame, which indexes
// groupTable, table_04 and table_10 to give spriteGroup, field_14 and field_1c. frameDelays holds one
// byte per frame, loaded into delayCountdown.
//
// WHERE THE BLOCK LIVES. CreateFighterTask stores &fighter+0x80 in binding 3 (FighterRecord.binding_1c),
// and CreateAttackEventTask stores &event+0x10 in binding 0 (AttackEventRecord.binding_80). The block's
// +0x18 then lands on fighter+0x98, the group DrawFighterSprite draws, and on event+0x28, the group
// UpdateAttackEventTask passes to DrawSpriteGroup. In both records the block ends exactly where the
// next known field begins (opponentTaskNode at +0xAC, attackerTaskNode at +0x3C). The two effect-task
// seeders in VS_EXE/EffectSystem.cs bind their workspace's +0x10 as binding 0 as well (FUN_800437ec
// through +0x50, FUN_8003fe98 through +0x48). That was the first case PCSX-Redux showed in a fight:
// SelectSpriteFrame entered from UpdateHitEffectTask (0x800436D0), binding 0 = workspace + 0x10.
//
// A TABLE ENTRY IS AN OFFSET UNLESS IT IS ALREADY AN ADDRESS. Each looked-up value is stored first, then
// has stream->streamBase added when it is not negative. The image spells that test two ways, `bltz`
// for sequence, frameDelays and spriteGroup, and `0x7FFFFFFF < value` (unsigned) for field_14 and
// field_1c. Both are the same test on a 32-bit value, and both are kept as written.
internal static class AnimStreamOps
{
    // GHIDRA: AnimStreamOp_SelectSpriteFrame @ 0x800554E8 (VS.EXE)
    // Entry 2. 612 bytes, no callees, restartPtr unused. Selects a sequence and restarts its delays:
    //   payload[0]  the VM binding holding the block
    //   payload[1]  flags — 8: first load the five table pointers from payload+6..+0x19;
    //               1: the sequence number is the byte a VM binding (index payload[2]) points at,
    //                  otherwise payload[2] itself, which is then also kept in sequenceId;
    //               4: keep the running frame and delay unless frameIndex has passed frameCount;
    //               2: the delay-row number is the byte a VM binding (index payload[3]) points at,
    //                  otherwise payload[3] itself
    // Then spriteGroup, field_14 and field_1c come from the sequence's FIRST triple (sequence[1..3]),
    // whatever frameIndex holds. Every store follows the instruction order.
    internal static void AnimStreamOp_SelectSpriteFrame(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int block = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload) * 4);
        byte flags = PsxRam.ReadU8(payload + 1);

        // 0x80055514 — flag 8: the five table pointers, in the image's order.
        if ((flags & 8) != 0)
        {
            PsxRam.WriteI32(block + 0x0c, PsxRam.ReadI32(payload + 6));   // sequenceTable
            PsxRam.WriteI32(block + 0x00, PsxRam.ReadI32(payload + 10));  // groupTable
            PsxRam.WriteI32(block + 0x08, PsxRam.ReadI32(payload + 14));  // delayTable
            PsxRam.WriteI32(block + 0x04, PsxRam.ReadI32(payload + 18));  // table_04
            PsxRam.WriteI32(block + 0x10, PsxRam.ReadI32(payload + 22));  // table_10
        }

        // 0x80055550 — the sequence.
        if ((flags & 1) != 0)
        {
            int bound = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 2) * 4);
            PsxRam.WriteI32(block + 0x24, PsxRam.ReadI32(PsxRam.ReadI32(block + 0x0c) + PsxRam.ReadU8(bound) * 4));
        }
        else
        {
            PsxRam.WriteI32(block + 0x24, PsxRam.ReadI32(PsxRam.ReadI32(block + 0x0c) + PsxRam.ReadU8(payload + 2) * 4));
            PsxRam.WriteU8(block + 0x28, PsxRam.ReadU8(payload + 2));    // sequenceId
        }

        // 0x800555B8 — `bltz`.
        int sequence = PsxRam.ReadI32(block + 0x24);
        if (sequence >= 0)
        {
            PsxRam.WriteI32(block + 0x24, sequence + PsxRam.ReadI32(stream));
        }

        PsxRam.WriteU8(block + 0x29, PsxRam.ReadU8(PsxRam.ReadI32(block + 0x24)));   // frameCount

        // 0x800555EC — restart unless flag 4 keeps a frame that is still in range.
        if ((flags & 4) == 0 || PsxRam.ReadU8(block + 0x29) < PsxRam.ReadU8(block + 0x2a))
        {
            PsxRam.WriteU8(block + 0x2a, 0);                               // frameIndex

            byte row;
            if ((flags & 2) == 0)
            {
                row = PsxRam.ReadU8(payload + 3);
            }
            else
            {
                row = PsxRam.ReadU8(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 3) * 4));
            }

            PsxRam.WriteI32(block + 0x20, PsxRam.ReadI32(PsxRam.ReadI32(block + 0x08) + row * 4));   // frameDelays
            int delays = PsxRam.ReadI32(block + 0x20);
            if (delays >= 0)
            {
                PsxRam.WriteI32(block + 0x20, delays + PsxRam.ReadI32(stream));
            }

            PsxRam.WriteU8(block + 0x2b, PsxRam.ReadU8(PsxRam.ReadI32(block + 0x20)));   // delayCountdown
        }

        // 0x80055690 — the first triple.
        int group = PsxRam.ReadI32(PsxRam.ReadI32(block + 0x00) + PsxRam.ReadU8(PsxRam.ReadI32(block + 0x24) + 1) * 4);
        PsxRam.WriteI32(block + 0x18, group);                                // spriteGroup
        if (group >= 0)
        {
            PsxRam.WriteI32(block + 0x18, group + PsxRam.ReadI32(stream));
        }

        uint entry04 = unchecked((uint)PsxRam.ReadI32(PsxRam.ReadI32(block + 0x04) + PsxRam.ReadU8(PsxRam.ReadI32(block + 0x24) + 2) * 4));
        PsxRam.WriteI32(block + 0x14, unchecked((int)entry04));             // field_14
        if (entry04 < 0x80000000)
        {
            PsxRam.WriteI32(block + 0x14, unchecked((int)entry04 + PsxRam.ReadI32(stream)));
        }

        uint entry10 = unchecked((uint)PsxRam.ReadI32(PsxRam.ReadI32(block + 0x10) + PsxRam.ReadU8(PsxRam.ReadI32(block + 0x24) + 3) * 4));
        PsxRam.WriteI32(block + 0x1c, unchecked((int)entry10));             // field_1c
        if (entry10 < 0x80000000)
        {
            PsxRam.WriteI32(block + 0x1c, unchecked((int)entry10 + PsxRam.ReadI32(stream)));
        }
    }

    // GHIDRA: AnimStreamOp_AdvanceSpriteFrame @ 0x8005574C (VS.EXE)
    // Entry 3. 428 bytes, no callees, restartPtr unused. Counts the current frame's delay down and,
    // when delayCountdown wraps to 0xFF, moves to the next frame:
    //   payload[0]  the VM binding holding the block
    //   payload[1]  bit 0 — loop: past the last frame, or past frame payload[2], go back to frame
    //               payload[3]; without it, stay on the last frame and stop there
    // The new frame's delay goes into delayCountdown, and its triple (sequence[frameIndex * 3 + 1..3])
    // gives spriteGroup, field_14 and field_1c. Every store follows the instruction order.
    internal static void AnimStreamOp_AdvanceSpriteFrame(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int block = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload) * 4);

        // 0x80055764 — nothing more happens until the countdown wraps.
        PsxRam.WriteU8(block + 0x2b, unchecked((byte)(PsxRam.ReadU8(block + 0x2b) - 1)));   // delayCountdown
        if (PsxRam.ReadU8(block + 0x2b) != 0xff)
        {
            return;
        }

        // 0x80055784 — the next frame.
        byte frameCount = PsxRam.ReadU8(block + 0x29);
        PsxRam.WriteU8(block + 0x2a, unchecked((byte)(PsxRam.ReadU8(block + 0x2a) + 1)));   // frameIndex
        if (PsxRam.ReadU8(block + 0x2a) >= frameCount)
        {
            if ((PsxRam.ReadU8(payload + 1) & 1) == 0)
            {
                // `addiu 255` then `sb`: frameCount - 1, and the delay is left as it is.
                PsxRam.WriteU8(block + 0x2a, unchecked((byte)(PsxRam.ReadU8(block + 0x29) + 0xff)));
                return;
            }

            PsxRam.WriteU8(block + 0x2a, PsxRam.ReadU8(payload + 3));
        }

        // 0x800557DC — with the loop bit, a frame past payload[2] also goes back to payload[3].
        if ((PsxRam.ReadU8(payload + 1) & 1) != 0 && PsxRam.ReadU8(payload + 2) < PsxRam.ReadU8(block + 0x2a))
        {
            PsxRam.WriteU8(block + 0x2a, PsxRam.ReadU8(payload + 3));
        }

        // 0x80055814 — the frame's delay, then its triple.
        byte frameIndex = PsxRam.ReadU8(block + 0x2a);
        PsxRam.WriteU8(block + 0x2b, PsxRam.ReadU8(PsxRam.ReadI32(block + 0x20) + frameIndex));   // delayCountdown
        int triple = frameIndex * 3;

        int group = PsxRam.ReadI32(PsxRam.ReadI32(block + 0x00) + PsxRam.ReadU8(PsxRam.ReadI32(block + 0x24) + triple + 1) * 4);
        PsxRam.WriteI32(block + 0x18, group);                                // spriteGroup
        if (group >= 0)
        {
            PsxRam.WriteI32(block + 0x18, group + PsxRam.ReadI32(stream));
        }

        uint entry04 = unchecked((uint)PsxRam.ReadI32(PsxRam.ReadI32(block + 0x04) + PsxRam.ReadU8(PsxRam.ReadI32(block + 0x24) + triple + 2) * 4));
        PsxRam.WriteI32(block + 0x14, unchecked((int)entry04));             // field_14
        if (entry04 < 0x80000000)
        {
            PsxRam.WriteI32(block + 0x14, unchecked((int)entry04 + PsxRam.ReadI32(stream)));
        }

        uint entry10 = unchecked((uint)PsxRam.ReadI32(PsxRam.ReadI32(block + 0x10) + PsxRam.ReadU8(PsxRam.ReadI32(block + 0x24) + triple + 3) * 4));
        PsxRam.WriteI32(block + 0x1c, unchecked((int)entry10));             // field_1c
        if (entry10 < 0x80000000)
        {
            PsxRam.WriteI32(block + 0x1c, unchecked((int)entry10 + PsxRam.ReadI32(stream)));
        }
    }
}
