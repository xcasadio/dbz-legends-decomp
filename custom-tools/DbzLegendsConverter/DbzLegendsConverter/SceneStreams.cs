namespace DbzLegendsConverter;

/// <summary>What the stream of a fighter or of an effect asks for besides its own record.</summary>
public interface ISceneStreamHost
{
    int NextRandom();

    /// <summary>The yaw and the pitch of the camera on screen, one step behind the one the commands set.</summary>
    ScenePoint ShownCameraAngles { get; }

    void PlaySound(uint record, int cue);
    void PlayVoice(uint record, int slot, int tone);
    void SpawnAfterimage(uint fighter);
    void SpawnAttack(uint fighter, uint data);

    /// <summary>The place of the hand of a fighter, where some projectiles start again.</summary>
    void SnapToAttacker(uint record);
}

/// <summary>
/// The streams of VS.EXE that move and draw the fighters and the effects (StepAnimStream @ 0x800539D0). A record holds:
/// +0 the base of its files, +4 the frame, +8 the stream, +0xC its table of bindings. A stream is a list of records: first
/// frame, last frame, size and operation, then its values.
/// </summary>
public sealed class SceneStreams(SceneMemory memory, SceneMath math, SceneHitTest hits, ISceneStreamHost host)
{
    private const uint ViewTable = 0x80082E24, CellRowTable = 0x80082E44, CellTable = 0x80082E54;
    private const int EndOfStream = 0xFFFF, OperationCount = 20;
    private const uint HitFlag = 0x80000000, GroundHitFlag = 0x10000000;

    /// <summary>Offsets in the picture block of a record.</summary>
    public const uint
        Groups = 0x00, Images = 0x04, Delays = 0x08, Sequences = 0x0C, HitSegments = 0x10, CurrentImage = 0x14, CurrentGroup = 0x18,
        CurrentHitSegments = 0x1C, DelayRow = 0x20, Sequence = 0x24, SequenceNumber = 0x28, PictureCount = 0x29, Picture = 0x2A, DelayLeft = 0x2B;

    private uint Bindings(uint record) => memory.ReadU32(record + 0xC);
    private uint Binding(uint record, int slot) => memory.ReadU32(Bindings(record) + (uint)slot * 4);
    private uint BindingAt(uint record, uint operand) => Binding(record, memory.ReadU8(operand));

    /// <summary>A pointer of a file: below 0x80000000 it counts from the start of the file.</summary>
    public uint Resolve(uint record, uint pointer) => pointer < 0x80000000 ? pointer + memory.ReadU32(record) : pointer;

    /// <summary>Starts a stream of a table (FUN_80053970).</summary>
    public void Start(uint record, uint table, int number)
    {
        memory.WriteU16(record + 4, 0);
        memory.WriteU32(record + 8, Resolve(record, memory.ReadU32(Resolve(record, table) + (uint)(ushort)number * 4)));
        memory.WriteU16(record + 6, 0);
    }

    public void Step(uint record)
    {
        uint current = memory.ReadU32(record + 8), restart = current;
        ushort frame = (ushort)(memory.ReadU16(record + 4) + 1);
        memory.WriteU16(record + 4, frame);
        int guard = 0;
        for (ushort first; (first = memory.ReadU16(current)) != EndOfStream;)
        {
            if (++guard > 10000)
                throw new InvalidDataException($"The stream at 0x{restart:X8} never ends.");

            uint values = current + 6;
            byte size = memory.ReadU8(current + 4), operation = memory.ReadU8(current + 5);
            if (first <= frame && frame <= memory.ReadU16(current + 2))
            {
                memory.WriteU32(record + 8, values);
                Run(operation, values, record, ref restart);
                values = memory.ReadU32(record + 8);
                frame = memory.ReadU16(record + 4);
            }

            current = values + size;
        }

        memory.WriteU32(record + 8, restart);
        if (memory.ReadU16(current + 2) <= frame)
            memory.WriteU16(record + 4, 0);
        if (memory.ReadU16(record + 6) == 0)
            memory.WriteU16(record + 6, 1);
    }

    private void Run(byte operation, uint values, uint record, ref uint restart)
    {
        switch (operation)
        {
            case 0: MoveWithinBounds(values, record); break;
            case 1: AimAtTarget(values, record); break;
            case 2: SelectSequence(values, record); break;
            case 3: NextPicture(values, record); break;
            case 4: MoveAlongAngles(values, record); break;
            case 5: BranchIf(values, record); break;
            case 6: CallNative(values, record, BindingAt(record, values)); break;
            case 7: MoveRotated(values, record); break;
            case 8: TestHits(values, record, onlyBoundNode: false); break;
            case 9: CallNative(values, record, record); break;
            case 10: PlaceAtOffset(values, record); break;
            case 11: restart = Resolve(record, (restart & 0xFFFF0000) | memory.ReadU16(values + 2)); break;
            case 12: Modify(values, record); break;
            case 13: StoreRandom(values, record); break;
            case 14: BranchOnFrame(values, record); break;
            case 15:
                memory.WriteU16(BindingAt(record, values + 1) + (memory.ReadU8(values + 2) & 0xFEu),
                    math.Distance(memory.ReadPoint(BindingAt(record, values + 3)), memory.ReadPoint(BindingAt(record, values + 4))));
                break;
            case 16: TestHits(values, record, onlyBoundNode: true); break;
            case 17: host.PlayVoice(record, memory.ReadS16(BindingAt(record, values)), memory.ReadU8(values + 1)); break;
            case 18: host.PlaySound(record, memory.ReadU8(values)); break;
            case 19: break;
            default:
                throw new InvalidDataException($"The stream at 0x{values - 6:X8} has the operation {operation}; there are {OperationCount}.");
        }
    }

    private void CallNative(uint values, uint record, uint argument)
    {
        int function = memory.ReadS32(values + 6);
        uint data = memory.ReadU32(values + 2);
        switch (function)
        {
            case 0: SetView(argument, ViewFrom(memory.ReadS16(argument + 0x11E))); break;
            case 1: host.SpawnAttack(argument, Resolve(record, data)); break;
            case 2: SetView(argument, (int)Resolve(record, data)); break;
            case 3: host.SpawnAfterimage(argument); break;
            case 4: ForgetHitOfTarget(argument); break;
            case 5: host.SnapToAttacker(argument); break;
            default: throw new InvalidDataException($"The stream at 0x{values - 6:X8} calls the function {function}, which is unknown.");
        }
    }

    /// <summary>The picture set for a fighter seen by the camera: 0 to 4, plus 0x80 when it is mirrored (FUN_80045AF0).</summary>
    public ushort ViewFrom(short yaw) => memory.ReadU16(ViewTable + (uint)((host.ShownCameraAngles.Y + yaw) & SceneMath.AngleMask) / 256 * 2);

    private byte CellFrom(short pitch, short yaw)
    {
        ScenePoint camera = host.ShownCameraAngles;
        int row = ((camera.Y + yaw) >> 8) & 0xF;
        int column = row is < 5 or > 10 ? pitch - camera.X : pitch + camera.X;
        column = row is 3 or 4 or 11 or 12 ? (pitch & 0xFFF) >> 8 : (column >> 8) & 0xF;
        return memory.ReadU8(CellTable + memory.ReadU8(CellRowTable + (uint)row) * 16u + (uint)column);
    }

    /// <summary>The cell of the picture table of a projectile, by its two angles (FUN_80045B70).</summary>
    public byte ProjectileCell(ScenePoint angles) => CellFrom(angles.Z, angles.Y);

    private void SetView(uint fighter, int view)
    {
        memory.WriteU32(fighter + 0x134, (memory.ReadU32(fighter + 0x134) & 0xFFFFFF00) | (uint)(view & 0xFF));
        uint tables = memory.ReadU32(fighter + 0x148) + (uint)(view & 0x3F) * 4, block = fighter + 0x80;
        memory.WriteU32(block + Images, Resolve(fighter, memory.ReadU32(tables)));
        memory.WriteU32(block + Sequences, Resolve(fighter, memory.ReadU32(tables + 0x1C)));
        memory.WriteU32(block + Sequence,
            Resolve(fighter, memory.ReadU32(memory.ReadU32(block + Sequences) + memory.ReadU8(block + SequenceNumber) * 4u)));
        ShowPicture(fighter, block, withHitSegments: false);
    }

    private void ShowPicture(uint record, uint block, bool withHitSegments = true)
    {
        uint picture = memory.ReadU32(block + Sequence) + memory.ReadU8(block + Picture) * 3u + 1;
        memory.WriteU32(block + CurrentGroup, Entry(Groups, 0));
        memory.WriteU32(block + CurrentImage, Entry(Images, 1));
        if (withHitSegments)
            memory.WriteU32(block + CurrentHitSegments, Entry(HitSegments, 2));

        uint Entry(uint table, uint column) =>
            Resolve(record, memory.ReadU32(memory.ReadU32(block + table) + memory.ReadU8(picture + column) * 4u));
    }

    private void SelectSequence(uint values, uint record)
    {
        uint block = BindingAt(record, values);
        byte flags = memory.ReadU8(values + 1);
        if ((flags & 8) != 0)
        {
            memory.WriteU32(block + Sequences, memory.ReadU32(values + 6));
            memory.WriteU32(block + Groups, memory.ReadU32(values + 10));
            memory.WriteU32(block + Delays, memory.ReadU32(values + 14));
            memory.WriteU32(block + Images, memory.ReadU32(values + 18));
            memory.WriteU32(block + HitSegments, memory.ReadU32(values + 22));
        }

        byte number = memory.ReadU8(values + 2);
        if ((flags & 1) != 0)
            number = memory.ReadU8(Binding(record, number));
        else
            memory.WriteU8(block + SequenceNumber, number);

        uint sequence = Resolve(record, memory.ReadU32(memory.ReadU32(block + Sequences) + number * 4u));
        memory.WriteU32(block + Sequence, sequence);
        byte count = memory.ReadU8(sequence);
        memory.WriteU8(block + PictureCount, count);
        if ((flags & 4) == 0 || count < memory.ReadU8(block + Picture))
        {
            memory.WriteU8(block + Picture, 0);
            byte row = memory.ReadU8(values + 3);
            if ((flags & 2) != 0)
                row = memory.ReadU8(Binding(record, row));
            uint delays = Resolve(record, memory.ReadU32(memory.ReadU32(block + Delays) + row * 4u));
            memory.WriteU32(block + DelayRow, delays);
            memory.WriteU8(block + DelayLeft, memory.ReadU8(delays));
        }

        // The original shows the first picture of the sequence here, whatever the current one is.
        byte current = memory.ReadU8(block + Picture);
        memory.WriteU8(block + Picture, 0);
        ShowPicture(record, block);
        memory.WriteU8(block + Picture, current);
    }

    private void NextPicture(uint values, uint record)
    {
        uint block = BindingAt(record, values);
        byte left = (byte)(memory.ReadU8(block + DelayLeft) - 1);
        memory.WriteU8(block + DelayLeft, left);
        if (left != 0xFF)
            return;

        byte count = memory.ReadU8(block + PictureCount), picture = (byte)(memory.ReadU8(block + Picture) + 1);
        bool loops = (memory.ReadU8(values + 1) & 1) != 0;
        if (picture >= count && !loops)
        {
            memory.WriteU8(block + Picture, count - 1);
            return;
        }

        if (picture >= count)
            picture = memory.ReadU8(values + 3);
        if (loops && memory.ReadU8(values + 2) < picture)
            picture = memory.ReadU8(values + 3);
        memory.WriteU8(block + Picture, picture);
        memory.WriteU8(block + DelayLeft, memory.ReadU8(memory.ReadU32(block + DelayRow) + picture));
        ShowPicture(record, block);
    }

    private void MoveWithinBounds(uint values, uint record)
    {
        uint velocity = BindingAt(record, values), position = BindingAt(record, values + 1), minimum = BindingAt(record, values + 2),
            maximum = BindingAt(record, values + 3), flags = BindingAt(record, values + 4);
        bool ignoreBounds = memory.ReadU8(values + 5) != 0;
        if (!ignoreBounds)
        {
            uint state = memory.ReadU32(flags) & 0xFFF8FFFF;
            for (uint axis = 0; axis < 3; axis++)
            {
                short low = memory.ReadS16(minimum + axis * 2), high = memory.ReadS16(maximum + axis * 2), place = memory.ReadS16(position + axis * 2);
                int step = memory.ReadS32(velocity + axis * 4);
                if (low != high && ((step < 0 && place + step < low) || (step > 0 && high < place + step)))
                    state |= 0x10000u << (int)axis;
            }

            memory.WriteU32(flags, state);
        }

        if (!ignoreBounds && (memory.ReadU32(flags) & 0x70000) != 0)
            return;
        for (uint axis = 0; axis < 3; axis++)
            memory.WriteU16(position + axis * 2, memory.ReadU16(position + axis * 2) + memory.ReadU16(velocity + axis * 4));
    }

    private void AimAtTarget(uint values, uint record)
    {
        uint angles = BindingAt(record, values + 2);
        memory.WritePoint(angles, math.Aim(memory.ReadPoint(BindingAt(record, values)), memory.ReadPoint(BindingAt(record, values + 1))));
        byte flags = memory.ReadU8(values + 3);
        uint cursor = values + 4;
        if ((flags & 1) != 0)
        {
            memory.WriteU16(angles + 2, (memory.ReadU16(angles + 2) + memory.ReadU16(cursor)) & SceneMath.AngleMask);
            cursor += 2;
        }

        if ((flags & 2) != 0)
        {
            memory.WriteU16(angles + 4, (memory.ReadU16(angles + 4) + memory.ReadU16(cursor)) & SceneMath.AngleMask);
            cursor += 2;
        }

        if ((flags & 0xC) == 0)
            return;
        uint target = BindingAt(record, cursor);
        uint value = memory.ReadU32(target) & 0xFFFFFF00;
        if ((flags & 4) != 0)
            value |= ViewFrom(memory.ReadS16(angles + 2));
        if ((flags & 8) != 0)
            value |= CellFrom(memory.ReadS16(angles + 4), memory.ReadS16(angles + 2));
        memory.WriteU32(target, value);
    }

    private void MoveAlongAngles(uint values, uint record)
    {
        uint source = BindingAt(record, values);
        ushort flags = memory.ReadU16(values + 8);
        int yaw = (flags & 2) != 0 ? memory.ReadU16(source + 2) + memory.ReadU16(values + 4) : 0;
        int pitch = (flags & 4) != 0 ? memory.ReadU16(source + 4) + memory.ReadU16(values + 2) : 0;
        int speed = (flags & 8) != 0 ? memory.ReadU16(Binding(record, memory.ReadS16(values + 6))) : memory.ReadU16(values + 6);
        StoreVelocity(BindingAt(record, values + 1), math.RotateFacing(speed, 0, 0, new ScenePoint(0, yaw, pitch)), (flags & 1) != 0);
    }

    private void MoveRotated(uint values, uint record)
    {
        uint source = BindingAt(record, values);
        ushort flags = memory.ReadU16(values + 8);
        var angles = new ScenePoint(0, (flags & 2) != 0 ? memory.ReadU16(source + 2) : 0, (flags & 4) != 0 ? memory.ReadU16(source + 4) : 0);
        SceneVector turned = math.RotateFacing(memory.ReadS16(values + 6), memory.ReadS16(values + 4), memory.ReadS16(values + 2), angles);
        StoreVelocity(BindingAt(record, values + 1), turned, (flags & 1) != 0);
    }

    private void StoreVelocity(uint output, SceneVector value, bool add)
    {
        memory.WriteS32(output, value.X + (add ? memory.ReadS32(output) : 0));
        memory.WriteS32(output + 4, value.Y + (add ? memory.ReadS32(output + 4) : 0));
        memory.WriteS32(output + 8, value.Z + (add ? memory.ReadS32(output + 8) : 0));
    }

    private void PlaceAtOffset(uint values, uint record)
    {
        uint angles = BindingAt(record, values + 12), origin = BindingAt(record, values + 7);
        byte flags = memory.ReadU8(values + 10);
        int pitch = (flags & 2) != 0 ? memory.ReadS16(angles + 4) : 0;
        int yaw = (flags & 4) != 0 ? (memory.ReadU16(angles + 2) - SceneMath.QuarterTurn) & SceneMath.AngleMask : 0;
        SceneVector turned = math.Rotation(0, yaw, pitch).Rotate(memory.ReadS16(values + 4), memory.ReadS16(values + 2), memory.ReadS16(values));
        ScenePoint from = memory.ReadPoint(origin);
        uint cleared = BindingAt(record, values + 9);
        memory.WriteU32(cleared, memory.ReadU32(cleared) & 0xBFFFFFFF);
        uint destination = BindingAt(record, values + 6);
        memory.WritePoint(destination, new ScenePoint(turned.X + from.X, turned.Y + from.Y, turned.Z + from.Z));
        memory.WriteU16(destination + 6, 0);
    }

    private void BranchIf(uint values, uint record)
    {
        byte mode = memory.ReadU8(values);
        uint left = BindingAt(record, values + 1);
        int second = memory.ReadU16(values + 4) | memory.ReadU16(values + 6) << 16;
        byte leftOffset = memory.ReadU8(values + 12), rightOffset = memory.ReadU8(values + 13);
        bool byBinding = (mode & 0x80) != 0;
        int first = 0;
        switch (mode & 0x30)
        {
            case 0x00:
                first = memory.ReadS32(left + (leftOffset & 0xFCu));
                if (byBinding)
                    second = memory.ReadS32(Binding(record, second) + (rightOffset & 0xFCu));
                break;
            case 0x10:
                first = memory.ReadS16(left + (leftOffset & 0xFEu));
                if (byBinding)
                    second = memory.ReadS16(Binding(record, second) + (rightOffset & 0xFEu));
                break;
            case 0x20:
                first = memory.ReadU8(left) + leftOffset;
                if (byBinding)
                    second = memory.ReadU8(Binding(record, second) + rightOffset);
                break;
            default:
                if ((mode & 0xF) is > 0 and < 11)
                    throw new InvalidDataException($"The branch at 0x{values:X8} has the mode 0x{mode:X2}, which reads no value.");
                break;
        }

        bool taken = (mode & 0xF) switch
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
            return;

        int target = (memory.ReadU16(values + 8) | memory.ReadU16(values + 10) << 16) - 14;
        memory.WriteU32(record + 8, Resolve(record, (uint)target));
        if (memory.ReadU16(values + 2) != 0)
            memory.WriteU16(record + 4, memory.ReadU16(values + 2));
    }

    private void BranchOnFrame(uint values, uint record)
    {
        int frame = memory.ReadU16(record + 4), start = memory.ReadU16(values - 6);
        switch (memory.ReadU8(values))
        {
            case 0:
                if (frame == start || (frame - start) % memory.ReadU16(values + 2) != 0)
                    return;
                break;
            case 1:
                if (start + memory.ReadU16(BindingAt(record, values + 2)) >= frame)
                    return;
                break;
            default:
                return;
        }

        if (memory.ReadU16(values + 4) != 0)
            memory.WriteU16(record + 4, memory.ReadU16(values + 4));
        memory.WriteU32(record + 8, Resolve(record, memory.ReadU32(values + 6) - 10));
    }

    private void Modify(uint values, uint record)
    {
        byte kind = memory.ReadU8(values);
        if (kind >= 18)
            return;

        uint first = BindingAt(record, values + 1);
        switch (kind)
        {
            case 0: memory.WriteU32(first, memory.ReadU32(values + 2)); return;
            case 1: memory.WriteU16(first, memory.ReadU16(values + 2)); return;
            case 2: memory.WriteU8(first, memory.ReadU8(values + 2)); return;
            case 3: memory.WriteU32(first, memory.ReadU32(first) | memory.ReadU32(values + 2)); return;
            case 4: memory.WriteU16(first, memory.ReadU16(first) | memory.ReadU16(values + 2)); return;
            case 5: memory.WriteU8(first, memory.ReadU8(first) | memory.ReadU8(values + 2)); return;
            case 6: memory.WriteU32(first, memory.ReadU32(first) & memory.ReadU32(values + 2)); return;
            case 7: memory.WriteU16(first, memory.ReadU16(first) & memory.ReadU16(values + 2)); return;
            case 8: memory.WriteU8(first, memory.ReadU8(first) & memory.ReadU8(values + 2)); return;
        }

        // A copy from one binding to another: 8, 16 or 32 bits on each side.
        uint from = memory.ReadU8(values + 2), to = memory.ReadU8(values + 4), second = BindingAt(record, values + 3);
        switch (kind)
        {
            case 9: memory.WriteU16(second + (to & 0xFE), memory.ReadU8(first + from)); break;
            case 10: memory.WriteU32(second + (to & 0xFC), memory.ReadU8(first + from)); break;
            case 11: memory.WriteU8(second + to, memory.ReadU8(first + (from & 0xFE))); break;
            case 12: memory.WriteS32(second + (to & 0xFC), memory.ReadS16(first + (from & 0xFE))); break;
            case 13: memory.WriteU8(second + to, memory.ReadU8(first + (from & 0xFC))); break;
            case 14: memory.WriteU16(second + (to & 0xFE), memory.ReadU16(first + (from & 0xFC))); break;
            case 15: memory.WriteU8(second + to, memory.ReadU8(first + from)); break;
            case 16: memory.WriteU16(second + (to & 0xFE), memory.ReadU16(first + (from & 0xFE))); break;
            case 17: memory.WriteU32(second + (to & 0xFC), memory.ReadU32(first + (from & 0xFC))); break;
        }
    }

    private void StoreRandom(uint values, uint record)
    {
        int low = (sbyte)memory.ReadU8(values), range = Math.Abs((sbyte)memory.ReadU8(values + 1) - low);
        int value = host.NextRandom() % range;
        uint target = BindingAt(record, values + 2);
        byte offset = memory.ReadU8(values + 3);
        switch (memory.ReadU8(values + 4))
        {
            case 0: memory.WriteU8(target + offset, value + low); break;
            case 1: memory.WriteU16(target + (offset & 0xFEu), (sbyte)value + low); break;
            case 2: memory.WriteS32(target + (offset & 0xFCu), (sbyte)value + low); break;
        }
    }

    private void ForgetHitOfTarget(uint fighter)
    {
        uint flags = memory.ReadU32(fighter + 0x134);
        if ((flags & HitFlag) != 0 && memory.ReadU32(fighter + 0xF4) == memory.ReadU32(memory.ReadU32(fighter + 0xAC) + 8) + 0xF8)
            memory.WriteU32(fighter + 0x134, flags & ~HitFlag);
    }

    /// <summary>
    /// The segments of the current picture, turned to the side of the fighter, against the ground and the fighters, or
    /// against one fighter only. A segment is a flag, then two points; the flag adds the velocity to the second one.
    /// </summary>
    private void TestHits(uint values, uint record, bool onlyBoundNode)
    {
        uint flags = BindingAt(record, values);
        memory.WriteU32(flags, memory.ReadU32(flags) & ~HitFlag);
        uint segments = memory.ReadU32(BindingAt(record, values + 1) + CurrentHitSegments);
        int count = memory.ReadS16(segments);
        if (count == 0)
            return;

        uint position = BindingAt(record, values + 2), velocity = BindingAt(record, values + 3);
        SceneMatrix rotation = math.Rotation(0, memory.ReadS16(BindingAt(record, values + 6) + 2), 0);
        byte options = memory.ReadU8(values + (onlyBoundNode ? 11u : 10u));
        bool ground = !onlyBoundNode && (options & 0x60) != 0x40, fighters = onlyBoundNode || (options & 0x60) != 0x20;
        for (int list = 0; list < 2; list++)
        {
            if (list == 0 ? !ground : !fighters)
                continue;

            uint segment = segments + 2;
            for (int i = 0; i < count; i++, segment += 14)
            {
                ScenePoint move = Turn(segment + 8), start = Turn(segment + 2), place = memory.ReadPoint(position);
                if (memory.ReadS16(segment) != 0)
                {
                    move = new ScenePoint(move.X + memory.ReadU16(velocity), move.Y + memory.ReadU16(velocity + 4), move.Z + memory.ReadU16(velocity + 8));
                }

                var origin = new ScenePoint(place.X + start.X, place.Y + start.Y, place.Z + start.Z);
                SceneHitTest.Hit? result = list == 0
                    ? hits.AgainstGround(origin, move)
                    : hits.AgainstFighters(origin, move, onlyBoundNode ? [BindingAt(record, values + 10)] : null);
                if (result is not { } hit)
                    continue;

                memory.WriteU32(velocity + 0xC, memory.ReadU16(values + 8));
                memory.WriteU32(flags, memory.ReadU32(flags) | HitFlag);
                StoreHit(values, record, options, hit, place, move, velocity);
                if (!onlyBoundNode && memory.ReadU32(hit.Node + 0xC) == SceneHitTest.GroundOwner)
                    memory.WriteU32(flags, memory.ReadU32(flags) | GroundHitFlag);
                return;
            }
        }

        ScenePoint Turn(uint point)
        {
            SceneVector turned = rotation.Rotate(memory.ReadS16(point), memory.ReadS16(point + 2), memory.ReadS16(point + 4));
            return new ScenePoint(turned.X, turned.Y, turned.Z);
        }
    }

    private void StoreHit(uint values, uint record, byte options, SceneHitTest.Hit hit, ScenePoint place, ScenePoint move, uint velocity)
    {
        if ((options & 2) != 0)
            memory.WriteU32(BindingAt(record, values + 4), hit.Node);
        if ((options & 4) != 0)
        {
            uint output = BindingAt(record, values + 5);
            memory.WritePoint(output, hit.Place);
            memory.WriteU16(output + 6, hit.Distance);
        }

        var done = new ScenePoint(hit.Place.X - place.X, hit.Place.Y - place.Y, hit.Place.Z - place.Z);
        if ((options & 8) != 0)
        {
            memory.WriteS32(velocity, done.X);
            memory.WriteS32(velocity + 4, done.Y);
            memory.WriteS32(velocity + 8, done.Z);
        }

        if ((options & 0x10) != 0)
            memory.WritePoint(BindingAt(record, values + 7), new ScenePoint(move.X - done.X, move.Y - done.Y, move.Z - done.Z));
    }
}
