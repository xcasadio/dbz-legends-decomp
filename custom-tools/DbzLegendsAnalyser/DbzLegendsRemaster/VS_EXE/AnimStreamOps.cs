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
// ALL TWENTY ARE PORTED: entries 2 and 3, the sprite opcodes (T5.1); entries 5, 11, 14 and 19, the
// control opcodes BranchIf, JumpStream, BranchOnFrame and Nop (T5.2); entries 12, 13 and 15, the
// data opcodes ModifyBinding, StoreRandom and StoreDistance (T5.3); entries 0, 1 and 4, the
// motion opcodes IntegrateBounded, AimAtTarget and ApplyVectorAlongAngles (T5.4); entries 7, 10, 17
// and 18, ApplyRotatedVector, PlaceAtRotatedOffset, PlayVoiceTone and PlaySoundCue (T5.5); entry 16,
// HitTestBoundNode (T5.6); entry 8, HitTestProximityLists (T5.7); entries 6 and 9, CallNative and
// CallNativeOnStream (T5.8), which reach the natives through FighterCombat.CallStreamNative.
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

    // GHIDRA: AnimStreamOp_BranchIf @ 0x8005515C (VS.EXE)
    // Entry 5. 652 bytes, no callees, restartPtr never written (the image reuses a2 as a scratch
    // register). Compares two values, and when the test holds moves the cursor:
    //   payload[0]      bits 0x30: how the first value is read; bit 0x80: the second value is read
    //                   through a binding too; bits 0x0F: the test
    //   payload[1]      the binding the first value is read through
    //   payload+2       halfword: the new frame when the branch is taken and this is not 0
    //   payload+4..+7   the second value, built from two halfwords; with bit 0x80 it is the INDEX of
    //                   the binding the second value is read through
    //   payload+8..+11  the target, built the same way
    //   payload[12/13]  the offsets for the first and second value
    // Bits 0x30 — 0x00: `lw` at binding + (offset & 0xFC); 0x10: `lh` at binding + (offset & 0xFE);
    // 0x20: `lbu` at the binding, plus payload[12] added to the VALUE for the first value but to the
    // ADDRESS for the second, as the image does. 0x30 loads nothing, so the test would compare the
    // incoming t1, a register StepAnimStream never sets, with the incoming a2, &local_18. Only test 0
    // (always) and tests 11..15 (never) are defined in that mode; the others throw rather than invent
    // a value for t1. None of the seven BranchIf records in the EXE's own effect streams uses it.
    // Tests, through the jump table at 0x800208B4 (a = first value, b = second, signed): 0 always;
    // 1 (a & b) != 0; 2 (a & b) != b; 3 (a & b) == b; 4 (a & b) == 0; 5 a == b; 6 a != b; 7 a < b;
    // 8 a <= b; 9 a > b; 10 a >= b; 11..15 never (`sltiu 11`).
    // Taken: streamPtr = target - 14, plus streamBase when that is not negative; StepAnimStream then
    // steps from there by the record's own length.
    internal static void AnimStreamOp_BranchIf(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        byte mode = PsxRam.ReadU8(payload);
        ushort newFrame = PsxRam.ReadU16(payload + 2);
        int first = 0;
        int second = 0;
        bool loaded = true;

        switch (mode & 0x30)
        {
            case 0x00:
            {
                // 0x800551B0 — words.
                int bindings = PsxRam.ReadI32(stream + 0xc);
                second = PsxRam.ReadU16(payload + 4) + (PsxRam.ReadU16(payload + 6) << 16);
                first = PsxRam.ReadI32((PsxRam.ReadU8(payload + 12) & 0xfc) + PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4));
                if ((mode & 0x80) != 0)
                {
                    second = PsxRam.ReadI32((PsxRam.ReadU8(payload + 13) & 0xfc) + PsxRam.ReadI32(bindings + second * 4));
                }
                break;
            }

            case 0x10:
            {
                // 0x80055210 — signed halfwords.
                int bindings = PsxRam.ReadI32(stream + 0xc);
                second = PsxRam.ReadU16(payload + 4) + (PsxRam.ReadU16(payload + 6) << 16);
                first = (short)PsxRam.ReadU16((PsxRam.ReadU8(payload + 12) & 0xfe) + PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4));
                if ((mode & 0x80) != 0)
                {
                    second = (short)PsxRam.ReadU16((PsxRam.ReadU8(payload + 13) & 0xfe) + PsxRam.ReadI32(bindings + second * 4));
                }
                break;
            }

            case 0x20:
            {
                // 0x80055270 — bytes.
                int bindings = PsxRam.ReadI32(stream + 0xc);
                first = PsxRam.ReadU8(PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4)) + PsxRam.ReadU8(payload + 12);
                second = PsxRam.ReadU16(payload + 4) + (PsxRam.ReadU16(payload + 6) << 16);
                if ((mode & 0x80) != 0)
                {
                    second = PsxRam.ReadU8(PsxRam.ReadI32(bindings + second * 4) + PsxRam.ReadU8(payload + 13));
                }
                break;
            }

            default:
                loaded = false;
                break;
        }

        // 0x800552C8 — the test.
        int test = mode & 0x0f;
        if (!loaded && test != 0 && test < 11)
        {
            throw new System.InvalidOperationException(
                $"AnimStreamOp_BranchIf: mode 0x{mode:X2} at 0x{payload:X8} tests the uninitialised t1 register (bits 0x30 = 0x30)");
        }

        bool taken = test switch
        {
            0 => true,
            1 => (first & second) != 0,
            2 => (first & second) != second,
            3 => (first & second) == second,
            4 => (first & second) == 0,
            5 => first == second,
            6 => first != second,
            7 => first < second,
            8 => first <= second,
            9 => first > second,
            10 => first >= second,
            _ => false,
        };

        if (!taken)
        {
            return;
        }

        // 0x800553A4 — the target less 14, `bltz`, then the frame.
        int target = PsxRam.ReadU16(payload + 8) + (PsxRam.ReadU16(payload + 10) << 16) - 14;
        PsxRam.WriteI32(stream + 8, target);
        if (target >= 0)
        {
            PsxRam.WriteI32(stream + 8, target + PsxRam.ReadI32(stream));
        }

        if (newFrame != 0)
        {
            PsxRam.WriteU16(stream + 4, newFrame);
        }
    }

    // GHIDRA: AnimStreamOp_JumpStream @ 0x80053AE8 (VS.EXE)
    // Entry 11. 52 bytes, no callees. Changes where StepAnimStream puts the cursor back when it reaches
    // the stream's end: `sh` stores the halfword at payload+2 into the LOW half of *restartPtr
    // (local_18[0], StepAnimStream's cursor snapshot) and keeps the high half; `lw` then reads the
    // whole word back, and streamBase is added when it is not negative.
    internal static void AnimStreamOp_JumpStream(int payload, int stream, int[] restartPtr)
    {
        restartPtr[0] = (restartPtr[0] & unchecked((int)0xffff0000)) | PsxRam.ReadU16(payload + 2);

        if (restartPtr[0] >= 0)
        {
            restartPtr[0] = restartPtr[0] + PsxRam.ReadI32(stream);
        }
    }

    // GHIDRA: AnimStreamOp_BranchOnFrame @ 0x800553E8 (VS.EXE)
    // Entry 14. 256 bytes, no callees, restartPtr unused. Moves the cursor on a frame condition, where
    // `start` is the current record's own start frame, the halfword at streamPtr - 6:
    //   payload[0] = 0: taken when frame != start and (frame - start) % payload+2 == 0, a signed `div`
    //                   whose zero divisor the image traps with `break 7` (thrown here);
    //   payload[0] = 1: taken when start + the halfword binding payload[2] points at < frame (`slt`);
    //   anything else: never taken.
    //   payload+4       halfword: the new frame when taken and this is not 0
    //   payload+6       word (`lw`): the target; streamPtr = target - 10, plus streamBase when that is
    //                   not negative
    internal static void AnimStreamOp_BranchOnFrame(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        byte kind = PsxRam.ReadU8(payload);
        if (kind == 0)
        {
            // 0x8005540C
            int frame = PsxRam.ReadU16(stream + 4);
            int start = PsxRam.ReadU16(PsxRam.ReadI32(stream + 8) - 6);
            if (frame == start)
            {
                return;
            }

            int period = PsxRam.ReadU16(payload + 2);
            if (period == 0)
            {
                throw new System.InvalidOperationException(
                    $"AnimStreamOp_BranchOnFrame: zero period at 0x{payload:X8} (the image traps with break 7)");
            }

            if ((frame - start) % period != 0)
            {
                return;
            }
        }
        else if (kind == 1)
        {
            // 0x8005546C
            int bound = PsxRam.ReadU16(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 2) * 4));
            int start = PsxRam.ReadU16(PsxRam.ReadI32(stream + 8) - 6);
            if (start + bound >= PsxRam.ReadU16(stream + 4))
            {
                return;
            }
        }
        else
        {
            return;
        }

        // 0x800554A0 — the frame, then the target less 10.
        if (PsxRam.ReadU16(payload + 4) != 0)
        {
            PsxRam.WriteU16(stream + 4, PsxRam.ReadU16(payload + 4));
        }

        int target = PsxRam.ReadI32(payload + 6) - 10;
        PsxRam.WriteI32(stream + 8, target);
        if (target >= 0)
        {
            PsxRam.WriteI32(stream + 8, target + PsxRam.ReadI32(stream));
        }
    }

    // GHIDRA: AnimStreamOp_Nop @ 0x80053AE0 (VS.EXE)
    // Entry 19. 8 bytes in the image: `jr ra` and its delay slot, nothing else.
    internal static void AnimStreamOp_Nop(int payload, int stream, int[] restartPtr)
    {
        _ = payload;
        _ = stream;
        _ = restartPtr;
    }

    // GHIDRA: AnimStreamOp_ModifyBinding @ 0x80053B1C (VS.EXE)
    // Entry 12. 1000 bytes, no callees, restartPtr unused. Writes into VM variables; payload[0]
    // selects one of 18 cases through the jump table at 0x8002086C (`sltiu 18`, larger does nothing).
    // `P1` below is the pointer binding payload[1] holds, `P3` the one binding payload[3] holds:
    //   0/1/2    store the word / halfword / byte at payload+2 at P1
    //   3/4/5    OR it into the word / halfword / byte at P1
    //   6/7/8    AND it into the word / halfword / byte at P1
    //   9/10     the byte at P1 + payload[2], zero-extended, into the halfword at P3 + (payload[4] &
    //            0xFE) / the word at P3 + (payload[4] & 0xFC)
    //   11/13/15 copy the byte at P1 + (payload[2] & 0xFE / & 0xFC / unmasked) to P3 + payload[4]
    //   12       the SIGNED halfword at P1 + (payload[2] & 0xFE) into the word at P3 + (payload[4] & 0xFC)
    //   14/16    copy the halfword at P1 + (payload[2] & 0xFC / & 0xFE) to P3 + (payload[4] & 0xFE)
    //   17       copy the word at P1 + (payload[2] & 0xFC) to P3 + (payload[4] & 0xFC)
    // Every width and mask is the instruction's own, and each case reads its operands in the image's order.
    internal static void AnimStreamOp_ModifyBinding(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        byte kind = PsxRam.ReadU8(payload);
        if (kind >= 18)
        {
            return;
        }

        int bindings = PsxRam.ReadI32(stream + 0xc);
        int p1 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4);

        switch (kind)
        {
            case 0: // 0x80053B54
                PsxRam.WriteI32(p1, PsxRam.ReadI32(payload + 2));
                break;
            case 1: // 0x80053B74
                PsxRam.WriteU16(p1, PsxRam.ReadU16(payload + 2));
                break;
            case 2: // 0x80053B94
                PsxRam.WriteU8(p1, PsxRam.ReadU8(payload + 2));
                break;
            case 3: // 0x80053BB4
                PsxRam.WriteI32(p1, PsxRam.ReadI32(p1) | PsxRam.ReadI32(payload + 2));
                break;
            case 4: // 0x80053BE0
                PsxRam.WriteU16(p1, (ushort)(PsxRam.ReadU16(p1) | PsxRam.ReadU16(payload + 2)));
                break;
            case 5: // 0x80053C0C
                PsxRam.WriteU8(p1, (byte)(PsxRam.ReadU8(p1) | PsxRam.ReadU8(payload + 2)));
                break;
            case 6: // 0x80053C38
                PsxRam.WriteI32(p1, PsxRam.ReadI32(p1) & PsxRam.ReadI32(payload + 2));
                break;
            case 7: // 0x80053C64
                PsxRam.WriteU16(p1, (ushort)(PsxRam.ReadU16(p1) & PsxRam.ReadU16(payload + 2)));
                break;
            case 8: // 0x80053C90
                PsxRam.WriteU8(p1, (byte)(PsxRam.ReadU8(p1) & PsxRam.ReadU8(payload + 2)));
                break;
            case 9: // 0x80053CBC
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteU16((PsxRam.ReadU8(payload + 4) & 0xfe) + p3, PsxRam.ReadU8(p1 + PsxRam.ReadU8(payload + 2)));
                break;
            }
            case 10: // 0x80053D00
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteI32((PsxRam.ReadU8(payload + 4) & 0xfc) + p3, PsxRam.ReadU8(p1 + PsxRam.ReadU8(payload + 2)));
                break;
            }
            case 11: // 0x80053D44, then the shared byte copy at 0x80053E60
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteU8(p3 + PsxRam.ReadU8(payload + 4), PsxRam.ReadU8((PsxRam.ReadU8(payload + 2) & 0xfe) + p1));
                break;
            }
            case 12: // 0x80053D80, then the shared word store at 0x80053EF4
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteI32((PsxRam.ReadU8(payload + 4) & 0xfc) + p3, (short)PsxRam.ReadU16((PsxRam.ReadU8(payload + 2) & 0xfe) + p1));
                break;
            }
            case 13: // 0x80053DC0, then 0x80053E60
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteU8(p3 + PsxRam.ReadU8(payload + 4), PsxRam.ReadU8((PsxRam.ReadU8(payload + 2) & 0xfc) + p1));
                break;
            }
            case 14: // 0x80053DFC, then the shared halfword copy at 0x80053EA0
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteU16((PsxRam.ReadU8(payload + 4) & 0xfe) + p3, PsxRam.ReadU16((PsxRam.ReadU8(payload + 2) & 0xfc) + p1));
                break;
            }
            case 15: // 0x80053E30, then 0x80053E60
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteU8(p3 + PsxRam.ReadU8(payload + 4), PsxRam.ReadU8(p1 + PsxRam.ReadU8(payload + 2)));
                break;
            }
            case 16: // 0x80053E70, then 0x80053EA0
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteU16((PsxRam.ReadU8(payload + 4) & 0xfe) + p3, PsxRam.ReadU16((PsxRam.ReadU8(payload + 2) & 0xfe) + p1));
                break;
            }
            case 17: // 0x80053EB8, then 0x80053EF4
            {
                int p3 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
                PsxRam.WriteI32((PsxRam.ReadU8(payload + 4) & 0xfc) + p3, PsxRam.ReadI32((PsxRam.ReadU8(payload + 2) & 0xfc) + p1));
                break;
            }
        }
    }

    // GHIDRA: AnimStreamOp_StoreRandom @ 0x80053F04 (VS.EXE)
    // Entry 13. 328 bytes, one callee (rand at 0x80079B4C, Kernel.rand here), restartPtr unused.
    // Draws rand() FIRST, then reads two SIGNED bytes, low = payload[0] and payload[1], and takes
    // rand() % |payload[1] - low| with a signed `div`; a zero range hits the image's `break 7` and
    // throws here. The result goes to the VM variable binding payload[2] holds, by payload[4]:
    //   0  the byte at binding + payload[3]: remainder + low, low 8 bits
    //   1  the halfword at binding + (payload[3] & 0xFE): (sbyte)remainder + low
    //   2  the word at binding + (payload[3] & 0xFC): (sbyte)remainder + low
    //   anything else: nothing stored, but rand() has still been drawn.
    internal static void AnimStreamOp_StoreRandom(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int random = Kernel.rand();
        int low = (sbyte)PsxRam.ReadU8(payload);
        int range = (sbyte)PsxRam.ReadU8(payload + 1) - low;
        if (range < 0)
        {
            range = -range;
        }

        if (range == 0)
        {
            throw new System.InvalidOperationException(
                $"AnimStreamOp_StoreRandom: empty range at 0x{payload:X8} (the image traps with break 7)");
        }

        int remainder = random % range;

        switch (PsxRam.ReadU8(payload + 4))
        {
            case 0: // 0x80053FA4
            {
                int target = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 2) * 4);
                PsxRam.WriteU8(target + PsxRam.ReadU8(payload + 3), unchecked((byte)(remainder + low)));
                break;
            }
            case 1: // 0x80053FD0
            {
                int value = (sbyte)remainder + low;
                int target = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 2) * 4);
                PsxRam.WriteU16((PsxRam.ReadU8(payload + 3) & 0xfe) + target, unchecked((ushort)value));
                break;
            }
            case 2: // 0x80054004
            {
                int target = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 2) * 4);
                PsxRam.WriteI32((PsxRam.ReadU8(payload + 3) & 0xfc) + target, (sbyte)remainder + low);
                break;
            }
        }
    }

    // GHIDRA: AnimStreamOp_StoreDistance @ 0x80054DA4 (VS.EXE)
    // Entry 15. 128 bytes, one callee (DistanceBetweenPositions, VS_EXE/AnimCmdMesh.cs), restartPtr
    // unused. The distance between the positions bindings payload[3] and payload[4] point at goes, as a
    // halfword, to binding payload[1] + (payload[2] & 0xFE). vmBindings is read again after the call,
    // as the image does.
    internal static void AnimStreamOp_StoreDistance(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int bindings = PsxRam.ReadI32(stream + 0xc);
        int distance = AnimCmdMesh.DistanceBetweenPositions(
            PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4),
            PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 4) * 4));

        int target = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 1) * 4);
        PsxRam.WriteU16((PsxRam.ReadU8(payload + 2) & 0xfe) + target, unchecked((ushort)distance));
    }

    // JUSTIFICATION: C# language bridge only
    // RELATION: AnimStreamOp_ApplyVectorAlongAngles and AnimStreamOp_ApplyRotatedVector each keep two
    // buffers on their own stack frame and hand their ADDRESSES to RotateVectorByAngles
    // (EffectSystem.FUN_800461fc): the angles at sp+16, which the callee reads, and a VECTOR at sp+24,
    // which it writes in one arm. The port has no PSX address for a C# local, so this block gives them
    // one, laid out as both frames lay them out: +0x00 the angles, +0x08 the VECTOR. The two handlers
    // share it because neither can run while the other is on the stack: both are entered only from
    // StepAnimStream's dispatcher and call nothing but RotateVectorByAngles. 0x807FFD38..0x807FFD4F is
    // stack (crt0 starts SP at 0x807FFFF8) and ends exactly where EffectSystem.cs's
    // Fun80042054FrameAddress (0x807FFD50) begins, the lowest of the blocks the port has carved out of
    // the stack, so it aliases none of them.
    private const int RotateVectorFrameAddress = unchecked((int)0x807FFD38);

    private static readonly byte[] RAM_applyVectorFrame = LibGpu.RamRegion(RotateVectorFrameAddress, 0x18);

    // JUSTIFICATION: C# language bridge only
    // RELATION: stands for the part of AnimStreamOp_HitTestBoundNode's 304-byte frame that it passes to
    // FighterCombat.FUN_800438c0 by address (jal at 0x800547C4): boundNodeList, the 0x40-byte block at
    // sp+24 whose next and prev make a one-node list, and the two SVECTORs local_98 (sp+152, the origin,
    // then the hit point) and local_90 (sp+160, the delta). The block keeps the frame's layout from sp+24:
    // +0x00 boundNodeList, +0x80 local_98, +0x88 local_90. The save block between them (sp+88) has no
    // address taken, so its two words stay C# locals. 0x807FFC98..0x807FFD27 is stack (crt0 starts SP at
    // 0x807FFFF8) and ends exactly where AnimCmdEffects.cs's AttSetFrameAddress (0x807FFD28) begins, the
    // lowest block the port had carved out of the stack, so it aliases none of them.
    private const int HitTestBoundNodeFrameAddress = unchecked((int)0x807FFC98);
    private const int BoundNodeListOffset = 0x00;
    private const int Local98Offset = 0x80;
    private const int Local90Offset = 0x88;

    private static readonly byte[] RAM_hitTestBoundNodeFrame = LibGpu.RamRegion(HitTestBoundNodeFrameAddress, 0x90);

    // JUSTIFICATION: C# language bridge only
    // RELATION: stands for the two SVECTORs AnimStreamOp_HitTestProximityLists keeps at sp+24 (local_a8, the
    // origin, then the hit point) and sp+32 (local_a0, the delta) and passes to FighterCombat.FUN_800438c0 by
    // address (jal at 0x80054320). The block keeps that layout: +0x00 local_a8, +0x08 local_a0. Its angles, the
    // turned VECTOR and the flag word go to libgte as objects. 0x807FFC88..0x807FFC97 is stack (crt0 starts SP
    // at 0x807FFFF8) and ends exactly where HitTestBoundNodeFrameAddress (0x807FFC98) begins, the lowest block
    // the port had carved out of the stack, so it aliases none of them.
    private const int HitTestProximityListsFrameAddress = unchecked((int)0x807FFC88);
    private const int LocalA8Offset = 0x00;
    private const int LocalA0Offset = 0x08;

    private static readonly byte[] RAM_hitTestProximityListsFrame = LibGpu.RamRegion(HitTestProximityListsFrameAddress, 0x10);

    // An explicit static constructor, so the region above is registered before the first handler of
    // this class runs rather than at whatever point the runtime chooses (beforefieldinit).
    static AnimStreamOps()
    {
    }

    // GHIDRA: AnimStreamOp_IntegrateBounded @ 0x80054E24 (VS.EXE)
    // Entry 0. 628 bytes, no callees, restartPtr unused. Adds a velocity to a position unless the step
    // would leave a box. The five bindings, in payload order: [0] the velocity (three words), [1] the
    // position, [2] the minimum and [3] the maximum (three halfwords each), [4] a flag word.
    // payload[5] = 0: bits 16..18 of the flag word are cleared first; then, for each axis whose minimum
    // and maximum differ, bit 16 + axis is set when position + velocity would fall below the minimum
    // (velocity < 0) or rise above the maximum (velocity > 0), compared signed on 32 bits.
    // payload[5] != 0 skips that test. Then, when the flag word has no bit of 0x70000 set, or when
    // payload[5] != 0, each position halfword gets the LOW halfword of its velocity added. The flag word
    // is read at that point in both modes, as the image does. Every store follows the instruction order.
    internal static void AnimStreamOp_IntegrateBounded(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int bindings = PsxRam.ReadI32(stream + 0xc);
        int velocity = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload) * 4);
        int position = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4);
        int minimum = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 2) * 4);
        int maximum = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
        int flags = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 4) * 4);

        if (PsxRam.ReadU8(payload + 5) == 0)
        {
            // 0x80054E9C — clear bits 16..18.
            int cleared = PsxRam.ReadI32(flags) & unchecked((int)0xfff8ffff);
            PsxRam.WriteI32(flags, cleared);

            // 0x80054EAC — X. The below-minimum store ORs onto the value just written, not a re-read.
            int low = (short)PsxRam.ReadU16(minimum);
            if (low != (short)PsxRam.ReadU16(maximum))
            {
                int step = PsxRam.ReadI32(velocity);
                if (step < 0 && (short)PsxRam.ReadU16(position) + step < low)
                {
                    PsxRam.WriteI32(flags, cleared | 0x10000);
                }

                step = PsxRam.ReadI32(velocity);
                if (step > 0 && (short)PsxRam.ReadU16(maximum) < (short)PsxRam.ReadU16(position) + step)
                {
                    PsxRam.WriteI32(flags, PsxRam.ReadI32(flags) | 0x10000);
                }
            }

            // 0x80054F28 — Y.
            low = (short)PsxRam.ReadU16(minimum + 2);
            if (low != (short)PsxRam.ReadU16(maximum + 2))
            {
                int step = PsxRam.ReadI32(velocity + 4);
                if (step < 0 && (short)PsxRam.ReadU16(position + 2) + step < low)
                {
                    PsxRam.WriteI32(flags, PsxRam.ReadI32(flags) | 0x20000);
                }

                step = PsxRam.ReadI32(velocity + 4);
                if (step > 0 && (short)PsxRam.ReadU16(maximum + 2) < (short)PsxRam.ReadU16(position + 2) + step)
                {
                    PsxRam.WriteI32(flags, PsxRam.ReadI32(flags) | 0x20000);
                }
            }

            // 0x80054FAC — Z.
            low = (short)PsxRam.ReadU16(minimum + 4);
            if (low != (short)PsxRam.ReadU16(maximum + 4))
            {
                int step = PsxRam.ReadI32(velocity + 8);
                if (step < 0 && (short)PsxRam.ReadU16(position + 4) + step < low)
                {
                    PsxRam.WriteI32(flags, PsxRam.ReadI32(flags) | 0x40000);
                }

                step = PsxRam.ReadI32(velocity + 8);
                if (step > 0 && (short)PsxRam.ReadU16(maximum + 4) < (short)PsxRam.ReadU16(position + 4) + step)
                {
                    PsxRam.WriteI32(flags, PsxRam.ReadI32(flags) | 0x40000);
                }
            }
        }

        // 0x80055030 — integrate: `lhu` the position and the velocity's low halfword, `addu`, `sh`.
        if ((PsxRam.ReadI32(flags) & 0x70000) == 0 || PsxRam.ReadU8(payload + 5) != 0)
        {
            PsxRam.WriteU16(position, (ushort)(PsxRam.ReadU16(position) + PsxRam.ReadU16(velocity)));
            PsxRam.WriteU16(position + 2, (ushort)(PsxRam.ReadU16(position + 2) + PsxRam.ReadU16(velocity + 4)));
            PsxRam.WriteU16(position + 4, (ushort)(PsxRam.ReadU16(position + 4) + PsxRam.ReadU16(velocity + 8)));
        }
    }

    // GHIDRA: AnimStreamOp_AimAtTarget @ 0x80054C10 (VS.EXE)
    // Entry 1. 404 bytes, three callees, restartPtr unused. ComputeYawPitchToTarget (AnimCmdMesh.cs) writes
    // the angles from the position binding payload[0] points at to the one payload[1] points at, into the
    // three halfwords binding payload[2] points at. payload[3] holds flags, and the bytes after it are read
    // through a cursor that only advances for the flags that are set:
    //   1        add the halfword at cursor + 1 to angles[1], masked 0xFFF; the cursor moves by 2
    //   2        the same for angles[2]
    //   4 or 8   the byte at cursor + 1 is a binding index; the low byte of that binding's word is
    //            cleared, then 4 ORs in FUN_80045af0(angles[1]) & 0xFFFF and 8 ORs in the sprite cell
    //            EffectSystem.FUN_80045b70(angles[2], angles[1]) (Ghidra's LookupSpriteCell), which the
    //            image returns zero-extended (`lbu`, `andi 0xFFFF`).
    // vmBindings is read again after each call, as the image does.
    internal static void AnimStreamOp_AimAtTarget(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int bindings = PsxRam.ReadI32(stream + 0xc);
        int angles = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 2) * 4);
        AnimCmdMesh.ComputeYawPitchToTarget(
            PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload) * 4),
            PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4),
            angles);

        // 0x80054C78
        byte flags = PsxRam.ReadU8(payload + 3);
        if (flags == 0)
        {
            return;
        }

        int cursor = payload + 3;
        if ((flags & 1) != 0)
        {
            cursor += 1;
            PsxRam.WriteU16(angles + 2, (ushort)((PsxRam.ReadU16(angles + 2) + PsxRam.ReadU16(cursor)) & 0xfff));
            cursor += 1;
        }

        if ((flags & 2) != 0)
        {
            cursor += 1;
            PsxRam.WriteU16(angles + 4, (ushort)((PsxRam.ReadU16(angles + 4) + PsxRam.ReadU16(cursor)) & 0xfff));
            cursor += 1;
        }

        if ((flags & 0xc) == 0)
        {
            return;
        }

        // 0x80054CE0 — the binding, its low byte cleared.
        int slot = PsxRam.ReadU8(cursor + 1) * 4;
        int target = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + slot);
        PsxRam.WriteI32(target, PsxRam.ReadI32(target) & unchecked((int)0xffffff00));

        if ((flags & 4) != 0)
        {
            // 0x80054D14
            ushort value = FighterCombat.FUN_80045af0((short)PsxRam.ReadU16(angles + 2));
            target = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + slot);
            PsxRam.WriteI32(target, (value & 0xffff) | PsxRam.ReadI32(target));
        }

        if ((flags & 8) != 0)
        {
            // 0x80054D50
            byte cell = EffectSystem.FUN_80045b70((short)PsxRam.ReadU16(angles + 4), (short)PsxRam.ReadU16(angles + 2));
            target = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + slot);
            PsxRam.WriteI32(target, (cell & 0xffff) | PsxRam.ReadI32(target));
        }
    }

    // GHIDRA: AnimStreamOp_ApplyVectorAlongAngles @ 0x80054990 (VS.EXE)
    // Entry 4. 348 bytes, one callee (RotateVectorByAngles, EffectSystem.FUN_800461fc), restartPtr
    // unused. Rotates the vector (vx, 0, 0) by three angles into a VECTOR:
    //   payload[0]  the binding holding the halfword triple the angles are taken from
    //   payload[1]  the binding holding the output VECTOR (three words)
    //   payload+8   halfword flags — 2: angles[1] = source[1] + the halfword at payload+4, unmasked;
    //               4: angles[2] = (source[2] + the halfword at payload+2) & 0xFFF; angles[0], and an
    //               angle whose flag is clear, stay 0;
    //               8: vx is the halfword the binding at the SIGNED index payload+6 points at, otherwise
    //               the halfword at payload+6 itself;
    //               1: rotate into a scratch VECTOR and ADD it to the output word by word, otherwise
    //               rotate straight into the output.
    // The angles and the scratch VECTOR sit at RotateVectorFrameAddress, as they sit on the image's frame.
    internal static void AnimStreamOp_ApplyVectorAlongAngles(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        // 0x800549B0 — both angle words cleared.
        PsxRam.WriteI32(RotateVectorFrameAddress + 4, 0);
        PsxRam.WriteI32(RotateVectorFrameAddress, 0);

        int bindings = PsxRam.ReadI32(stream + 0xc);
        int source = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload) * 4);
        int output = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4);

        if ((PsxRam.ReadU16(payload + 8) & 2) != 0)
        {
            PsxRam.WriteU16(RotateVectorFrameAddress + 2, (ushort)(PsxRam.ReadU16(source + 2) + PsxRam.ReadU16(payload + 4)));
        }

        if ((PsxRam.ReadU16(payload + 8) & 4) != 0)
        {
            PsxRam.WriteU16(RotateVectorFrameAddress + 4, (ushort)((PsxRam.ReadU16(source + 4) + PsxRam.ReadU16(payload + 2)) & 0xfff));
        }

        // 0x80054A24 — vx.
        ushort vx;
        if ((PsxRam.ReadU16(payload + 8) & 8) != 0)
        {
            vx = PsxRam.ReadU16(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + (short)PsxRam.ReadU16(payload + 6) * 4));
        }
        else
        {
            vx = PsxRam.ReadU16(payload + 6);
        }

        // 0x80054A6C — rotate.
        if ((PsxRam.ReadU16(payload + 8) & 1) != 0)
        {
            EffectSystem.FUN_800461fc((short)vx, 0, 0, RotateVectorFrameAddress, RotateVectorFrameAddress + 8);
            PsxRam.WriteI32(output, PsxRam.ReadI32(output) + PsxRam.ReadI32(RotateVectorFrameAddress + 8));
            PsxRam.WriteI32(output + 4, PsxRam.ReadI32(output + 4) + PsxRam.ReadI32(RotateVectorFrameAddress + 12));
            PsxRam.WriteI32(output + 8, PsxRam.ReadI32(output + 8) + PsxRam.ReadI32(RotateVectorFrameAddress + 16));
        }
        else
        {
            EffectSystem.FUN_800461fc((short)vx, 0, 0, RotateVectorFrameAddress, output);
        }
    }

    // GHIDRA: AnimStreamOp_ApplyRotatedVector @ 0x80054AEC (VS.EXE)
    // Entry 7. 292 bytes, one callee (RotateVectorByAngles, EffectSystem.FUN_800461fc), restartPtr unused.
    // Rotates the vector (payload+6, payload+4, payload+2) by angles copied from a halfword triple, into a
    // VECTOR:
    //   payload[0]  the binding holding the halfword triple the angles come from
    //   payload[1]  the binding holding the output VECTOR (three words)
    //   payload+8   halfword flags — 2: angles[1] = source[1]; 4: angles[2] = source[2], both copied as
    //               they are, nothing added or masked; angles[0], and an angle whose flag is clear, stay 0;
    //               1: rotate into a scratch VECTOR and ADD it to the output word by word, otherwise
    //               rotate straight into the output.
    // Its frame lays the angles and the scratch VECTOR out as ApplyVectorAlongAngles does, at sp+16 and
    // sp+24, so it uses the same block at RotateVectorFrameAddress.
    internal static void AnimStreamOp_ApplyRotatedVector(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        // 0x80054B0C — both angle words cleared.
        PsxRam.WriteI32(RotateVectorFrameAddress + 4, 0);
        PsxRam.WriteI32(RotateVectorFrameAddress, 0);

        int bindings = PsxRam.ReadI32(stream + 0xc);
        int source = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload) * 4);
        int output = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4);

        if ((PsxRam.ReadU16(payload + 8) & 2) != 0)
        {
            PsxRam.WriteU16(RotateVectorFrameAddress + 2, PsxRam.ReadU16(source + 2));
        }

        if ((PsxRam.ReadU16(payload + 8) & 4) != 0)
        {
            PsxRam.WriteU16(RotateVectorFrameAddress + 4, PsxRam.ReadU16(source + 4));
        }

        // 0x80054B6C — the vector: vx from payload+6, vy from payload+4, vz from payload+2.
        short vx = (short)PsxRam.ReadU16(payload + 6);
        short vy = (short)PsxRam.ReadU16(payload + 4);
        short vz = (short)PsxRam.ReadU16(payload + 2);

        // 0x80054B90 — rotate.
        if ((PsxRam.ReadU16(payload + 8) & 1) != 0)
        {
            EffectSystem.FUN_800461fc(vx, vy, vz, RotateVectorFrameAddress, RotateVectorFrameAddress + 8);
            PsxRam.WriteI32(output, PsxRam.ReadI32(output) + PsxRam.ReadI32(RotateVectorFrameAddress + 8));
            PsxRam.WriteI32(output + 4, PsxRam.ReadI32(output + 4) + PsxRam.ReadI32(RotateVectorFrameAddress + 12));
            PsxRam.WriteI32(output + 8, PsxRam.ReadI32(output + 8) + PsxRam.ReadI32(RotateVectorFrameAddress + 16));
        }
        else
        {
            EffectSystem.FUN_800461fc(vx, vy, vz, RotateVectorFrameAddress, output);
        }
    }

    // GHIDRA: AnimStreamOp_PlaceAtRotatedOffset @ 0x800558F8 (VS.EXE)
    // Entry 10. 716 bytes, six libgte callees, restartPtr unused. Places a point at an offset turned by an
    // orientation, from a base position:
    //   payload+0..+5  the offset, halfwords: vz at payload+0, vy at +2, vx at +4
    //   payload[6]     the binding holding the destination; its first word gets x | y << 16, its second z
    //   payload[7]     the binding holding the base position (a halfword triple)
    //   payload[9]     the binding holding a word whose bit 30 is cleared
    //   payload[10]    flags — 2: the orientation's vz = the halfword at binding payload[12] + 4;
    //                  4: its vy = (the halfword at binding payload[12] + 2) - 0x400, masked 0xFFF;
    //                  its vx, and an angle whose flag is clear, stay 0
    //   payload[12]    the binding holding the orientation's halfword triple
    // Between PushMatrix and PopMatrix: RotMatrix of the orientation, a zero translation, SetRotMatrix then
    // SetTransMatrix (the image's order), then RotTrans of the offset. Each output halfword is the low
    // halfword of a rotated component plus the base's halfword, as the image adds them (`lhu`, `addu`, `sh`).
    // DEVIATION — the image also computes the three differences destination - result, saturated to 16
    // bits, into its own frame (sp+24..sp+29), and reads none of them again; they are not computed here.
    // DEVIATION — the destination's second word is `lw` of sp+20, and this function never writes the high
    // halfword of that word (sp+22): the console stores whatever an earlier frame left there. It is 0 here,
    // the posture this port takes for other uninitialised stack reads (a defined value because C# needs one,
    // not a claim about what the console held).
    internal static void AnimStreamOp_PlaceAtRotatedOffset(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int destination = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 6) * 4);
        LibGte.PushMatrix();

        // 0x80055938 — the orientation.
        LibGte.SVECTOR orientation = new() { vx = 0, vy = 0, vz = 0 };
        if ((PsxRam.ReadU8(payload + 10) & 2) != 0)
        {
            orientation.vz = (short)PsxRam.ReadU16(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 12) * 4) + 4);
        }

        if ((PsxRam.ReadU8(payload + 10) & 4) != 0)
        {
            orientation.vy = (short)((PsxRam.ReadU16(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 12) * 4) + 2) - 0x400) & 0xfff);
        }

        // 0x800559BC — the rotation, a zero translation, installed rotation first.
        LibGte.MATRIX matrix = new();
        LibGte.RotMatrix(orientation, matrix);
        matrix.t[2] = 0;
        matrix.t[1] = 0;
        matrix.t[0] = 0;
        LibGte.SetRotMatrix(matrix);
        LibGte.SetTransMatrix(matrix);

        // 0x800559E8 — the offset, turned.
        LibGte.SVECTOR offset = new()
        {
            vx = (short)PsxRam.ReadU16(payload + 4),
            vy = (short)PsxRam.ReadU16(payload + 2),
            vz = (short)PsxRam.ReadU16(payload),
        };
        LibGte.VECTOR turned = new();
        int[] flag = new int[2];
        LibGte.RotTrans(offset, turned, flag);

        // 0x80055A10 — base + turned offset, halfword by halfword; the binding is read again each time.
        ushort x = (ushort)((ushort)turned.vx + PsxRam.ReadU16(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 7) * 4)));
        ushort y = (ushort)((ushort)turned.vy + PsxRam.ReadU16(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 7) * 4) + 2));
        ushort z = (ushort)((ushort)turned.vz + PsxRam.ReadU16(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 7) * 4) + 4));
        LibGte.PopMatrix();

        // 0x80055B60 — bit 30 of binding payload[9] cleared, then the destination's two words.
        int cleared = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 9) * 4);
        PsxRam.WriteI32(cleared, PsxRam.ReadI32(cleared) & unchecked((int)0xbfffffff));
        PsxRam.WriteI32(destination, x | (y << 16));
        PsxRam.WriteI32(destination + 4, z);
    }

    // GHIDRA: AnimStreamOp_PlayVoiceTone @ 0x80055BC4 (VS.EXE)
    // Entry 17. 80 bytes, one callee (FUN_8005f480, VS_EXE/SoundDriver.cs), restartPtr unused. Keys a voice
    // on: the slot is the SIGNED halfword binding payload[0] points at, the note offset is payload[1]. The
    // image also loads a2 with the pointer binding payload[2] holds, but FUN_8005f480 sets a2 to 0 (`addu
    // $a2,$zero,$zero` at 0x8005F4C8, a delay slot that always runs) before anything reads it, so that third
    // argument is dead and the port's two-parameter call is exact. The return value is dropped, as the
    // image drops it.
    internal static void AnimStreamOp_PlayVoiceTone(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int bindings = PsxRam.ReadI32(stream + 0xc);
        int slot = (short)PsxRam.ReadU16(PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload) * 4));
        SoundDriver.FUN_8005f480(slot, PsxRam.ReadU8(payload + 1));
    }

    // GHIDRA: AnimStreamOp_PlaySoundCue @ 0x80055C14 (VS.EXE)
    // Entry 18. 88 bytes, one callee (FUN_8005ef20, VS_EXE/SoundEffects.cs), restartPtr unused. Unless the
    // battle context's flag word (DAT_8008d320 + 0x10) has any of the bits 0x04000004 set, plays combat
    // sound-effect cue payload[0] with the pointer binding payload[1] holds. The return value is dropped,
    // as the image drops it.
    internal static void AnimStreamOp_PlaySoundCue(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        if ((PsxRam.ReadI32(BattleManager.DAT_8008d320 + BattleState.CtxFlags) & 0x04000004) != 0)
        {
            return;
        }

        SoundEffects.FUN_8005ef20(PsxRam.ReadU8(payload), PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 1) * 4));
    }

    // GHIDRA: AnimStreamOp_HitTestBoundNode @ 0x800544F4 (VS.EXE)
    // Entry 16. 1180 bytes, restartPtr unused. Callees: PushMatrix, RotMatrix, SetTransMatrix, SetRotMatrix,
    // RotTrans twice per entry, FighterCombat.FUN_800438c0 in mode 1, and PopMatrix. Casts the segments of
    // a hit table, turned about y, through one node:
    //   payload[0]   the binding holding the flag word: bit 31 is cleared first, and set on a hit
    //   payload[1]   the binding whose word at +0x1C points at the hit table: a halfword count, then count
    //                entries of seven halfwords, a flag, the origin's offset and the delta
    //   payload[2]   the binding holding the base position (halfwords)
    //   payload[3]   the binding holding three words whose low halfwords are added to the turned delta
    //                when the entry's flag is not 0; on a hit, its word +0x0C takes the halfword at
    //                payload+8, and with flag 8 its three words take the crossing's offset from the base
    //   payload[4]   with flag 2, the binding that takes the hit node
    //   payload[5]   with flag 4, the binding that takes the hit SVECTOR, pad (the distance) included
    //   payload[6]   the binding whose halfword at +2 is the angle about y
    //   payload[7]   with flag 0x10, the binding that takes the delta minus the crossing's offset
    //   payload[10]  the binding holding the node; its next and prev are saved, cleared, and restored
    //   payload[11]  the flags above
    // For each entry in order: delta = the turned delta (plus payload[3]'s halfwords when the entry's flag
    // is set), origin = base + the turned offset, then FUN_800438c0(the one-node list, origin, delta,
    // origin, 1), which writes the hit into the origin's SVECTOR. The first hit ends the loop.
    // A count of 0 returns at once, after bit 31 is cleared, without touching the matrix or the node.
    internal static void AnimStreamOp_HitTestBoundNode(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        // 0x80054528
        int bindings = PsxRam.ReadI32(stream + 0xc);
        int local_58 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload) * 4);
        PsxRam.WriteI32(local_58, PsxRam.ReadI32(local_58) & 0x7fffffff);

        // 0x80054558
        bindings = PsxRam.ReadI32(stream + 0xc);
        int psVar9 = PsxRam.ReadI32(PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4) + 0x1c);
        int local_50 = (short)PsxRam.ReadU16(psVar9);
        if (local_50 == 0)
        {
            return;
        }

        // 0x80054588: the bindings read at 0x8005455C serve again.
        int puVar8 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 2) * 4);
        int piVar7 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
        int hitNodeBinding = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 4) * 4);
        int puVar11 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 5) * 4);
        LibGte.SVECTOR local_88 = new()
        {
            vx = 0,
            vy = (short)PsxRam.ReadU16(PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 6) * 4) + 2),
            vz = 0,
        };

        // 0x800545F0: the node's links are saved.
        bindings = PsxRam.ReadI32(stream + 0xc);
        int savedNext = PsxRam.ReadI32(PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 10) * 4));
        int local_48 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 7) * 4);
        int savedPrev = PsxRam.ReadI32(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 10) * 4) + 4);

        // 0x80054644: the one-node list, and the node cut off from its own list.
        int psVar10 = psVar9 + 2;
        PsxRam.WriteI32(HitTestBoundNodeFrameAddress + BoundNodeListOffset + 4,
            PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 10) * 4));
        int boundNode = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 10) * 4);
        int iVar6 = 0;
        PsxRam.WriteI32(boundNode + 4, 0);
        PsxRam.WriteI32(boundNode, 0);

        // 0x80054680: the list's next is stored in PushMatrix's delay slot.
        PsxRam.WriteI32(HitTestBoundNodeFrameAddress + BoundNodeListOffset, 0);
        LibGte.PushMatrix();

        // 0x80054688: RotMatrix writes the rotation into MATRIX_80084ca4, and SetTransMatrix then
        // SetRotMatrix load that matrix.
        // JUSTIFICATION: C# language bridge only
        // RELATION: the SDK takes MATRIX objects, so the rotation is written back to 0x80084CA4 where
        // RotMatrix writes it, and the translation SetTransMatrix loads is read from there.
        LibGte.MATRIX matrix = new();
        LibGte.RotMatrix(local_88, matrix);
        for (int i = 0; i < 9; i++)
        {
            PsxRam.WriteU16(AnimCmdMesh.DAT_80084ca4 + i * 2, unchecked((ushort)matrix.m[i]));
        }

        matrix.t[0] = PsxRam.ReadI32(AnimCmdMesh.DAT_80084ca4 + 0x14);
        matrix.t[1] = PsxRam.ReadI32(AnimCmdMesh.DAT_80084ca4 + 0x18);
        matrix.t[2] = PsxRam.ReadI32(AnimCmdMesh.DAT_80084ca4 + 0x1c);
        LibGte.SetTransMatrix(matrix);
        LibGte.SetRotMatrix(matrix);

        // 0x800546AC
        byte bVar1 = PsxRam.ReadU8(payload + 11);
        if (local_50 > 0)
        {
            LibGte.VECTOR local_80 = new();
            int[] alStack_70 = new int[2];
            psVar9 = psVar10 + 6;
            do
            {
                // 0x800546D0: the delta, turned.
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset, PsxRam.ReadU16(psVar9 + 2));
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset + 2, PsxRam.ReadU16(psVar9 + 4));
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset + 4, PsxRam.ReadU16(psVar9 + 6));
                LibGte.RotTrans(
                    new LibGte.SVECTOR
                    {
                        vx = (short)PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset),
                        vy = (short)PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 2),
                        vz = (short)PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 4),
                    },
                    local_80, alStack_70);

                // 0x800546FC
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local90Offset, unchecked((ushort)local_80.vx));
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local90Offset + 2, unchecked((ushort)local_80.vy));
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local90Offset + 4, unchecked((ushort)local_80.vz));
                if ((short)PsxRam.ReadU16(psVar10) != 0)
                {
                    // 0x80054724
                    PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local90Offset,
                        unchecked((ushort)(PsxRam.ReadU16(piVar7) + (ushort)local_80.vx)));
                    PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local90Offset + 2,
                        unchecked((ushort)(PsxRam.ReadU16(piVar7 + 4) + (ushort)local_80.vy)));
                    PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local90Offset + 4,
                        unchecked((ushort)(PsxRam.ReadU16(piVar7 + 8) + (ushort)local_80.vz)));
                }

                // 0x80054754: the origin's offset, turned.
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset, PsxRam.ReadU16(psVar9 - 4));
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset + 2, PsxRam.ReadU16(psVar9 - 2));
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset + 4, PsxRam.ReadU16(psVar9));
                LibGte.RotTrans(
                    new LibGte.SVECTOR
                    {
                        vx = (short)PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset),
                        vy = (short)PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 2),
                        vz = (short)PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 4),
                    },
                    local_80, alStack_70);

                // 0x80054784: origin = base + the turned offset.
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset,
                    unchecked((ushort)(PsxRam.ReadU16(puVar8) + (ushort)local_80.vx)));
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset + 2,
                    unchecked((ushort)(PsxRam.ReadU16(puVar8 + 2) + (ushort)local_80.vy)));
                PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset + 4,
                    unchecked((ushort)(PsxRam.ReadU16(puVar8 + 4) + (ushort)local_80.vz)));

                // 0x800547C4: origin and hit are the same SVECTOR.
                int hitNode = FighterCombat.FUN_800438c0(
                    HitTestBoundNodeFrameAddress + BoundNodeListOffset,
                    HitTestBoundNodeFrameAddress + Local98Offset,
                    HitTestBoundNodeFrameAddress + Local90Offset,
                    HitTestBoundNodeFrameAddress + Local98Offset,
                    1);
                if (hitNode != 0)
                {
                    // 0x800547D8
                    PsxRam.WriteI32(piVar7 + 0xc, PsxRam.ReadU16(payload + 8));
                    PsxRam.WriteI32(local_58, PsxRam.ReadI32(local_58) | unchecked((int)0x80000000));
                    if ((bVar1 & 2) != 0)
                    {
                        PsxRam.WriteI32(hitNodeBinding, hitNode);
                    }

                    if ((bVar1 & 4) != 0)
                    {
                        // 0x8005481C
                        PsxRam.WriteU16(puVar11, PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset));
                        PsxRam.WriteU16(puVar11 + 2, PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 2));
                        PsxRam.WriteU16(puVar11 + 4, PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 4));
                        PsxRam.WriteU16(puVar11 + 6, PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 6));
                    }

                    // 0x8005484C: the crossing, as an offset from the base.
                    int uVar4 = PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset) - PsxRam.ReadU16(puVar8);
                    PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset, unchecked((ushort)uVar4));
                    PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset + 2,
                        unchecked((ushort)(PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 2) - PsxRam.ReadU16(puVar8 + 2))));
                    PsxRam.WriteU16(HitTestBoundNodeFrameAddress + Local98Offset + 4,
                        unchecked((ushort)(PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 4) - PsxRam.ReadU16(puVar8 + 4))));
                    if ((bVar1 & 8) != 0)
                    {
                        // 0x80054890
                        PsxRam.WriteI32(piVar7, (short)uVar4);
                        PsxRam.WriteI32(piVar7 + 4, (short)PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 2));
                        PsxRam.WriteI32(piVar7 + 8, (short)PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 4));
                    }

                    if ((bVar1 & 0x10) != 0)
                    {
                        // 0x800548C0
                        PsxRam.WriteU16(local_48, unchecked((ushort)(PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local90Offset)
                            - PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset))));
                        PsxRam.WriteU16(local_48 + 2, unchecked((ushort)(PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local90Offset + 2)
                            - PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 2))));
                        PsxRam.WriteU16(local_48 + 4, unchecked((ushort)(PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local90Offset + 4)
                            - PsxRam.ReadU16(HitTestBoundNodeFrameAddress + Local98Offset + 4))));
                    }

                    break;
                }

                // 0x80054900
                psVar9 = psVar9 + 14;
                iVar6 = iVar6 + 1;
                psVar10 = psVar10 + 14;
            }
            while (iVar6 < local_50);
        }

        // 0x80054918: the node's own links come back; the second store is PopMatrix's delay slot.
        PsxRam.WriteI32(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 10) * 4), savedNext);
        PsxRam.WriteI32(PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 10) * 4) + 4, savedPrev);
        LibGte.PopMatrix();
    }

    // GHIDRA: AnimStreamOp_HitTestProximityLists @ 0x8005404C (VS.EXE)
    // Entry 8. 1192 bytes, restartPtr unused. Callees: PushMatrix, RotMatrix, SetTransMatrix, SetRotMatrix,
    // RotTrans twice per entry, FighterCombat.FUN_800438c0, and PopMatrix. AnimStreamOp_HitTestBoundNode's cast,
    // through the two lists of HitboxNode_ARRAY_80083c78 instead of one node. The payload is laid out the same
    // way up to payload+8 (the flag word, the hit table, the base, the three words, the hit node binding, the hit
    // SVECTOR binding, the angle, the delta-minus-crossing binding, the halfword for word +0x0C); payload[10]
    // holds the flags. Flags 2, 4, 8 and 0x10 act as in HitTestBoundNode, and bits 0x60 pick the lists: 0x20
    // list 0 alone, 0x40 list 1 alone, anything else list 0 then list 1. Each list is cast in the mode of its
    // own index, so list 0 also walks the grid cells with the ground node. The first hit ends both loops; when
    // the hit node's ownTaskNode is -1, the ground node, the flag word also gets 0x10000000.
    internal static void AnimStreamOp_HitTestProximityLists(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        // 0x80054088
        int local_70 = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload) * 4);
        PsxRam.WriteI32(local_70, PsxRam.ReadI32(local_70) & 0x7fffffff);

        // 0x800540B4
        int bindings = PsxRam.ReadI32(stream + 0xc);
        int psVar8 = PsxRam.ReadI32(PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 1) * 4) + 0x1c);
        int local_68 = (short)PsxRam.ReadU16(psVar8);
        if (local_68 == 0)
        {
            return;
        }

        // 0x800540E4: the bindings read at 0x800540B8 serve again.
        int puVar7 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 2) * 4);
        int piVar6 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 3) * 4);
        int hitNodeBinding = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 4) * 4);
        int local_50 = PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 5) * 4);
        psVar8 = psVar8 + 2;
        LibGte.SVECTOR local_98 = new()
        {
            vx = 0,
            vy = (short)PsxRam.ReadU16(PsxRam.ReadI32(bindings + PsxRam.ReadU8(payload + 6) * 4) + 2),
            vz = 0,
        };

        // 0x80054168: the bindings are read again; local_48 is stored in PushMatrix's delay slot.
        int local_48 = PsxRam.ReadI32(PsxRam.ReadI32(stream + 0xc) + PsxRam.ReadU8(payload + 7) * 4);
        LibGte.PushMatrix();

        // 0x80054188: RotMatrix writes the rotation into MATRIX_80084ca4, and SetTransMatrix then
        // SetRotMatrix load that matrix.
        // JUSTIFICATION: C# language bridge only
        // RELATION: the SDK takes MATRIX objects, so the rotation is written back to 0x80084CA4 where
        // RotMatrix writes it, and the translation SetTransMatrix loads is read from there.
        LibGte.MATRIX matrix = new();
        LibGte.RotMatrix(local_98, matrix);
        for (int i = 0; i < 9; i++)
        {
            PsxRam.WriteU16(AnimCmdMesh.DAT_80084ca4 + i * 2, unchecked((ushort)matrix.m[i]));
        }

        matrix.t[0] = PsxRam.ReadI32(AnimCmdMesh.DAT_80084ca4 + 0x14);
        matrix.t[1] = PsxRam.ReadI32(AnimCmdMesh.DAT_80084ca4 + 0x18);
        matrix.t[2] = PsxRam.ReadI32(AnimCmdMesh.DAT_80084ca4 + 0x1c);
        LibGte.SetTransMatrix(matrix);
        LibGte.SetRotMatrix(matrix);

        // 0x800541AC: which lists.
        byte bVar1 = PsxRam.ReadU8(payload + 10);
        int local_58 = psVar8;
        int uVar2;
        int local_60;
        if ((bVar1 & 0x60) == 0x20)
        {
            // 0x800541D4
            uVar2 = 0;
            local_60 = 1;
        }
        else
        {
            uVar2 = (bVar1 & 0x60) == 0x40 ? 1 : 0;
            local_60 = 2;
        }

        // 0x800541E4
        if (uVar2 < local_60)
        {
            LibGte.VECTOR local_90 = new();
            int[] alStack_80 = new int[2];
            int iVar9 = uVar2 * 0x3c;
            do
            {
                // 0x80054214
                int iVar5 = 0;
                if (local_68 > 0)
                {
                    int psVar4 = psVar8 + 6;
                    do
                    {
                        // 0x80054228: the delta, turned.
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset, PsxRam.ReadU16(psVar4 + 2));
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2, PsxRam.ReadU16(psVar4 + 4));
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4, PsxRam.ReadU16(psVar4 + 6));
                        LibGte.RotTrans(
                            new LibGte.SVECTOR
                            {
                                vx = (short)PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset),
                                vy = (short)PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2),
                                vz = (short)PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4),
                            },
                            local_90, alStack_80);

                        // 0x80054254
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA0Offset, unchecked((ushort)local_90.vx));
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA0Offset + 2, unchecked((ushort)local_90.vy));
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA0Offset + 4, unchecked((ushort)local_90.vz));
                        if ((short)PsxRam.ReadU16(psVar8) != 0)
                        {
                            // 0x8005427C
                            PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA0Offset,
                                unchecked((ushort)(PsxRam.ReadU16(piVar6) + (ushort)local_90.vx)));
                            PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA0Offset + 2,
                                unchecked((ushort)(PsxRam.ReadU16(piVar6 + 4) + (ushort)local_90.vy)));
                            PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA0Offset + 4,
                                unchecked((ushort)(PsxRam.ReadU16(piVar6 + 8) + (ushort)local_90.vz)));
                        }

                        // 0x800542AC: the origin's offset, turned.
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset, PsxRam.ReadU16(psVar4 - 4));
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2, PsxRam.ReadU16(psVar4 - 2));
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4, PsxRam.ReadU16(psVar4));
                        LibGte.RotTrans(
                            new LibGte.SVECTOR
                            {
                                vx = (short)PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset),
                                vy = (short)PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2),
                                vz = (short)PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4),
                            },
                            local_90, alStack_80);

                        // 0x800542E4: origin = base + the turned offset.
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset,
                            unchecked((ushort)(PsxRam.ReadU16(puVar7) + (ushort)local_90.vx)));
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2,
                            unchecked((ushort)(PsxRam.ReadU16(puVar7 + 2) + (ushort)local_90.vy)));
                        PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4,
                            unchecked((ushort)(PsxRam.ReadU16(puVar7 + 4) + (ushort)local_90.vz)));

                        // 0x80054320: list uVar2 of HitboxNode_ARRAY_80083c78, in mode uVar2; origin and hit are the
                        // same SVECTOR.
                        int hitNode = FighterCombat.FUN_800438c0(
                            FighterCombat.HitboxNode_ARRAY_80083c78Address + iVar9,
                            HitTestProximityListsFrameAddress + LocalA8Offset,
                            HitTestProximityListsFrameAddress + LocalA0Offset,
                            HitTestProximityListsFrameAddress + LocalA8Offset,
                            uVar2);
                        if (hitNode != 0)
                        {
                            // 0x80054334
                            PsxRam.WriteI32(piVar6 + 0xc, PsxRam.ReadU16(payload + 8));
                            PsxRam.WriteI32(local_70, PsxRam.ReadI32(local_70) | unchecked((int)0x80000000));
                            if ((bVar1 & 2) != 0)
                            {
                                PsxRam.WriteI32(hitNodeBinding, hitNode);
                            }

                            if ((bVar1 & 4) != 0)
                            {
                                // 0x80054378
                                PsxRam.WriteU16(local_50, PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset));
                                PsxRam.WriteU16(local_50 + 2, PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2));
                                PsxRam.WriteU16(local_50 + 4, PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4));
                                PsxRam.WriteU16(local_50 + 6, PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 6));
                            }

                            // 0x800543AC: the crossing, as an offset from the base.
                            int uVar4 = PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset) - PsxRam.ReadU16(puVar7);
                            PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset, unchecked((ushort)uVar4));
                            PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2,
                                unchecked((ushort)(PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2) - PsxRam.ReadU16(puVar7 + 2))));
                            PsxRam.WriteU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4,
                                unchecked((ushort)(PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4) - PsxRam.ReadU16(puVar7 + 4))));
                            if ((bVar1 & 8) != 0)
                            {
                                // 0x800543F4
                                PsxRam.WriteI32(piVar6, (short)uVar4);
                                PsxRam.WriteI32(piVar6 + 4, (short)PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2));
                                PsxRam.WriteI32(piVar6 + 8, (short)PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4));
                            }

                            if ((bVar1 & 0x10) != 0)
                            {
                                // 0x80054420
                                PsxRam.WriteU16(local_48, unchecked((ushort)(PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA0Offset)
                                    - PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset))));
                                PsxRam.WriteU16(local_48 + 2, unchecked((ushort)(PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA0Offset + 2)
                                    - PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 2))));
                                PsxRam.WriteU16(local_48 + 4, unchecked((ushort)(PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA0Offset + 4)
                                    - PsxRam.ReadU16(HitTestProximityListsFrameAddress + LocalA8Offset + 4))));
                            }

                            // 0x8005445C: the ground node.
                            if (PsxRam.ReadI32(hitNode + 0xc) == -1)
                            {
                                PsxRam.WriteI32(local_70, PsxRam.ReadI32(local_70) | 0x10000000);
                            }

                            goto LAB_800544b8;
                        }

                        // 0x80054488
                        psVar4 = psVar4 + 14;
                        iVar5 = iVar5 + 1;
                        psVar8 = psVar8 + 14;
                    }
                    while (iVar5 < local_68);
                }

                // 0x800544A0
                uVar2 = uVar2 + 1;
                psVar8 = local_58;
                iVar9 = iVar9 + 0x3c;
            }
            while (uVar2 < local_60);
        }

    LAB_800544b8:
        LibGte.PopMatrix();
    }

    // GHIDRA: AnimStreamOp_CallNative @ 0x80055098 (VS.EXE)
    // Entry 6. 108 bytes, restartPtr unused. Calls a native of the table PTR_FUN_80083c60 (entries 20..25 of
    // the opcode table): the index is the word at payload+6, a0 is the value of binding payload[0], and a1
    // is the word at payload+2, plus stream->streamBase when that word is not negative. Nothing bounds the
    // index. The `jalr` at 0x800550EC goes through FighterCombat.CallStreamNative, and the handler returns
    // right after it.
    internal static void AnimStreamOp_CallNative(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        byte slot = PsxRam.ReadU8(payload);
        int data = PsxRam.ReadI32(payload + 2);
        int bindings = PsxRam.ReadI32(stream + 0xc);
        int index = PsxRam.ReadI32(payload + 6);
        int binding = PsxRam.ReadI32(bindings + slot * 4);
        uint target = unchecked((uint)PsxRam.ReadI32(FighterCombat.StreamNativeTableAddress + index * 4));
        if (data >= 0)
        {
            data = data + PsxRam.ReadI32(stream);
        }

        FighterCombat.CallStreamNative(target, binding, data);
    }

    // GHIDRA: AnimStreamOp_CallNativeOnStream @ 0x80055104 (VS.EXE)
    // Entry 9. 88 bytes, restartPtr unused. AnimStreamOp_CallNative with the stream itself in a0 instead of a
    // binding's value. The image reads the index at payload+6 before the word at payload+2, and the port
    // keeps that order (`jalr` at 0x80055144).
    internal static void AnimStreamOp_CallNativeOnStream(int payload, int stream, int[] restartPtr)
    {
        _ = restartPtr;

        int index = PsxRam.ReadI32(payload + 6);
        int data = PsxRam.ReadI32(payload + 2);
        uint target = unchecked((uint)PsxRam.ReadI32(FighterCombat.StreamNativeTableAddress + index * 4));
        if (data >= 0)
        {
            data = data + PsxRam.ReadI32(stream);
        }

        FighterCombat.CallStreamNative(target, stream, data);
    }
}
