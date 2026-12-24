using PsxTools;

namespace DbzLegendsConverter;

/// <summary>The stream loop and the commands on places, variables and jumps. Command names are those of the texts of VS.EXE.</summary>
public sealed partial class SceneEvaluator
{
    private const int NoOperation = 0xF, CopyOperation = 8, RandomOperation = 11;
    private const int ScreenDepths = 0x800;

    /// <summary>ExecuteAnimStreamBatch @ 0x80036768.</summary>
    private void RunCommands()
    {
        StepPictures();
        int active = 0;
        for (int index = 0; index < StreamCount; index++)
        {
            uint slot = Streams + (uint)index * 4, countdown = Countdowns + (uint)index * 2, start = _memory.ReadU32(slot);
            if (start == 0)
                continue;

            active++;
            uint at = start;
            for (int guard = 0; _memory.ReadU16(at) != 0; guard++)
            {
                if (guard == 100000)
                    throw Unsupported(at, "the commands of one step never end");
                at = RunCommand(at, index);
            }

            ushort left = _memory.ReadU16(countdown);
            _memory.WriteU16(countdown, left - 1);
            if (left != 1)
                continue;
            if (_memory.ReadU32(slot) == 0)
                continue;
            _memory.WriteU32(slot, at + 4);
            _memory.WriteU16(countdown, _memory.ReadU16(at + 2));
        }

        CheckStateWaits();
        StepVolume();
        RollFixedPalettes();
        IsOver = active == 0;
    }

    private InvalidDataException Unsupported(uint at, string reason) =>
        new($"'{_name}', step {StepCount}, command 0x{_memory.ReadU16(at):X4} at 0x{at - SceneFile:X}: {reason}.");

    private uint RunCommand(uint at, int stream)
    {
        SceneCommand command = Decode(at);
        uint next = at + (uint)command.ByteLength;
        ushort[] w = command.Words;
        int flags = command.Flags;
        switch (command.Opcode)
        {
            case 0x01: break;
            case 0x03: LoadTexture(w, flags); break;
            case 0x05: SetState(w, flags); break;
            case 0x06: SetTriple(w, PositionOf(flags), PositionOf); break;
            case 0x07: SetTriple(w, AnglesOf(flags), AnglesOf); break;
            case 0x08: SetTriple(w, ScaleOf(flags), ScaleOf); break;
            case 0x09: PlaceGroup(w, flags); break;
            case 0x0A: DrawGroup(w, flags); break;
            case 0x0B: RollPalette(w, flags); break;
            case 0x0C: MoveCamera(w, flags); break;
            case 0x0D: SetTexture(w, flags); break;
            case 0x0E: SetColor(w, flags); break;
            case 0x0F: Compare(w, flags); break;
            case 0x10: AddLength(w, flags); break;
            case 0x11: LinkParts(at, w, flags); break;
            case 0x12: SetMaximumLength(w, flags); break;
            case 0x13: SetCornerColors(w, flags); break;
            case 0x14: Utility(at, w, flags); break;
            case 0x15:
                WriteVariable((sbyte)(w[1] >> 8), DistanceBetween(PositionOf(flags), PositionOf(w[1] & 0xFF)));
                break;
            case 0x16: SumLengths(w, flags); break;
            case SceneCommandReader.BitCheck: return CheckBits(w, flags, next, stream);
            case 0x18: SetVariable(w, flags); break;
            case SceneCommandReader.EndStream:
                _memory.WriteU32(Streams + (uint)stream * 4, 0);
                _memory.WriteU16(Countdowns + (uint)stream * 2, 1);
                break;
            case 0x1A: MoveCorners(w, flags, 0); break;
            case 0x1B: MoveCorners(w, flags, 2); break;
            case 0x1C: MoveCorners(w, flags, 4); break;
            case 0x31: MoveCorners(w, flags, 6); break;
            case 0x1D: SetMove(w, flags); break;
            case 0x1E: AimAt(w, flags); break;
            case 0x1F: MoveTowards(w, flags); break;
            case 0x20: SetUv(w, flags); break;
            case 0x21: SetEffect(w, flags); break;
            case 0x22: Attack(w, flags); break;
            case SceneCommandReader.If: return Branch(command);
            case 0x25: SetScreenCorners(w, flags); break;
            case 0x26: SetDepth(w, flags); break;
            case 0x27: StartPicture(w, flags); break;
            case 0x28: Throw(w, flags); break;
            case 0x29: FindWithin(w, flags); break;
            case 0x2A: SetFighterDepth(w, flags); break;
            case 0x2B: SetFighterTint(w, flags); break;
            case 0x2C:
                if ((flags & 1) == 0)
                    StepPictures();
                else
                    _work.AsSpan((int)(PictureSlots - Work), StreamCount * 4).Clear();
                break;
            case 0x2D: PlaySound(SceneSoundKind.Scene, w, flags); break;
            case 0x30: PlaySound(SceneSoundKind.Battle, w, flags); break;
            case 0x2E: SetVolume(w); break;
            case 0x2F: Voice(w, flags); break;
            case 0x32: CharacterVoice(w, flags); break;
            default: throw Unsupported(at, "this command is unknown");
        }

        return next;
    }

    private SceneCommand Decode(uint at)
    {
        int offset = (int)(at - SceneFile);
        if (!_commands.TryGetValue(offset, out SceneCommand command))
            _commands[offset] = command = SceneCommandReader.Read(_file, offset, _name);
        return command;
    }

    private short Variable(int index) => _memory.ReadS16(Variables + (uint)index * 2);
    private void WriteVariable(int index, int value) => _memory.WriteU16(Variables + (uint)index * 2, value);

    /// <summary>Sets bits of a variable; it keeps 16 bits, so its sign never counts here.</summary>
    private void RaiseVariable(int index, int bits) => WriteVariable(index, _memory.ReadU16(Variables + (uint)index * 2) | bits);

    /// <summary>A value of a command, or the variable it names.</summary>
    private short Value(ushort word, bool isVariable) => isVariable ? Variable((short)word) : (short)word;

    /// <summary>FUN_8003F540.</summary>
    private short Operate(int current, int operation, int value)
    {
        short left = (short)current, right = (short)value;
        switch (operation)
        {
            case 0: return right;
            case 1: return (short)(left + right);
            case 2: return (short)(left - right);
            case 3: return (short)(left | right);
            case 4: return (short)(left & right);
            case 5: return (short)(left ^ right);
            case 6: return (short)(left * right);
            case 7: return (short)(left / right);
            case 9: return (short)(right - left);
            case 10:
                WriteVariable(right, left);
                return left;
            case RandomOperation: return (short)(left + (right & NextRandom()));
            case 12: return (short)(left % right);
            default: return left;
        }
    }

    /// <summary>FUN_8003F228: a role, a place of the scene, or an effect; 0 when nobody plays the role.</summary>
    private uint PositionOf(int selector)
    {
        if ((selector & 0x10) != 0)
            return Positions + (uint)(selector & 0xF) * 8;
        if ((selector & 0x20) != 0)
        {
            uint effect = _memory.ReadU32(EffectSlots + (uint)(selector & 0xF) * 4);
            return effect == 0 ? 0 : effect + 0x3C;
        }

        return selector is < 0 or >= RoleCount || _roles[selector] == 0 ? 0 : _roles[selector] + FighterPosition;
    }

    /// <summary>FUN_8003F2B0: a role, a rotation of the scene, or the camera.</summary>
    private uint AnglesOf(int selector)
    {
        if ((selector & 0x10) != 0)
            return Rotations + (uint)(selector & 0xF) * 8;
        if (selector >= RoleCount)
            return CameraAngles;
        return selector < 0 || _roles[selector] == 0 ? 0 : _roles[selector] + FighterAngles;
    }

    private uint ScaleOf(int selector) => (selector & 0x10) != 0 ? Scales + (uint)(selector & 0xF) * 8 : 0;

    /// <summary>trans_set, rotate_set and scale_set: three operations of five bits, then their values.</summary>
    private void SetTriple(ushort[] w, uint target, Func<int, uint> select)
    {
        int operations = w[1], next = 2;
        for (uint axis = 0; axis < 3; axis++, operations >>= 5)
        {
            int operation = operations & 0xF;
            if (operation == NoOperation)
                continue;

            short value = Value(w[next++], (operations & 0x10) != 0);
            if (target == 0)
                continue;
            if (operation != CopyOperation)
            {
                _memory.WriteU16(target + axis * 2, Operate(_memory.ReadS16(target + axis * 2), operation, value));
                continue;
            }

            uint source = select(value);
            if (source != 0)
                _memory.WriteU16(target + axis * 2, _memory.ReadU16(source + axis * 2));
            else
                WarnOnce($"A place is copied from the selector 0x{value:X}, which nobody plays; it is kept as it was.");
        }
    }

    private void WarnOnce(string message)
    {
        if (!_warnings.Contains(message))
            _warnings.Add(message);
    }

    private void SetVariable(ushort[] w, int flags)
    {
        int operation = flags;
        short value = (short)w[2];
        if ((flags & 0x10) != 0)
        {
            operation = flags & 0xF;
            value = Variable(value);
        }

        int index = (short)w[1];
        WriteVariable(index, operation == CopyOperation ? Variable(value) : Operate(Variable(index), operation, value));
    }

    /// <summary>cmp_set: sets bits of a variable when a comparison holds; it never clears them.</summary>
    private void Compare(ushort[] w, int flags)
    {
        int left = Variable(w[1] & 0xF), right = Variable((w[1] >> 4) & 0xF) + (short)w[3];
        bool holds = flags switch
        {
            0 => left == right,
            1 => left != right,
            2 => left > right,
            3 => left >= right,
            4 => left < right,
            5 => left <= right,
            _ => false,
        };
        if (holds)
            RaiseVariable((sbyte)(w[1] >> 8), w[2]);
    }

    /// <summary>bit_chk: when the bits are set, starts the step again next time, skips the rest of it, or jumps.</summary>
    private uint CheckBits(ushort[] w, int flags, uint next, int stream)
    {
        int bits = Variable(flags & 0xF);
        if ((flags & 0x10) != 0)
            bits = ~bits;
        bits &= w[1];
        if ((flags & 0x20) == 0 ? bits == 0 : bits != w[1])
            return next;

        uint countdown = Countdowns + (uint)stream * 2;
        switch (flags & 0xC0)
        {
            case 0x00:
                _memory.WriteU16(countdown, 1);
                return _memory.ReadU32(Streams + (uint)stream * 4) - 4;
            case 0x40:
                while (_memory.ReadU16(next) != 0)
                    next += 2;
                _memory.WriteU16(countdown, 1);
                return next;
            case 0x80:
                _memory.WriteU16(countdown, 1);
                return HeaderSlot((short)w[2]);
            default:
                return next;
        }
    }

    /// <summary>if_set: goes on, or jumps past its label.</summary>
    private uint Branch(SceneCommand command)
    {
        ushort[] w = command.Words;
        int[] targets = SceneCommandReader.IfTargets(_file, command, _name);
        if (targets.Length == 1)
            return SceneFile + (uint)targets[0];

        int bits = Variable(w[1] >> 8);
        if ((w[1] & 0x10) != 0)
            bits = ~bits;
        bits &= w[2];
        bool holds = (w[1] & 0x20) == 0 ? bits != 0 : bits == w[2];
        return SceneFile + (uint)targets[holds ? 0 : 1];
    }

    private short DistanceBetween(uint from, uint to)
    {
        ScenePoint a = _memory.ReadPoint(from), b = _memory.ReadPoint(to);
        short x = (short)(a.X - b.X), y = (short)(a.Y - b.Y), z = (short)(a.Z - b.Z);
        return (short)_math.SquareRoot(unchecked(x * x + y * y + z * z));
    }

    /// <summary>movexp_set: the move of the next commands, in front of a rotation (FUN_80047550).</summary>
    private void SetMove(ushort[] w, int flags)
    {
        ushort pitch = w[1];
        short length = Value(w[3], (pitch & 0x1000) != 0), yaw = Value(w[2], (pitch & 0x2000) != 0);
        if ((pitch & 0x4000) != 0)
            pitch = (ushort)Variable(pitch & 0xFFF);
        uint angles = AnglesOf(flags & 0x3F);
        if (angles == 0)
            return;

        SceneVector move = Forward(angles, pitch & 0xFFF, yaw, length);
        _memory.WriteS32(Move, move.X);
        _memory.WriteS32(Move + 4, move.Y);
        _memory.WriteS32(Move + 8, move.Z);
    }

    private SceneVector Forward(uint angles, int pitch, int yaw, short length) =>
        _math.Rotation(0, (_memory.ReadU16(angles + 2) + yaw - SceneMath.QuarterTurn) & SceneMath.AngleMask,
            (_memory.ReadU16(angles + 4) + pitch) & SceneMath.AngleMask).Rotate(length, 0, 0);

    private ScenePoint ReadMove() => new(_memory.ReadS32(Move), _memory.ReadS32(Move + 4), _memory.ReadS32(Move + 8));

    /// <summary>dist_set: turns something towards a place.</summary>
    private void AimAt(ushort[] w, int flags)
    {
        uint from = PositionOf((sbyte)flags), to = PositionOf(w[1] & 0xFF), angles = AnglesOf(w[1] >> 8);
        if (from == 0 || to == 0 || angles == 0)
            return;
        ScenePoint aim = _math.Aim(_memory.ReadPoint(from), _memory.ReadPoint(to));
        _memory.WritePoint(angles, new ScenePoint(aim.X, (aim.Y + w[2]) & SceneMath.AngleMask, aim.Z));
    }

    /// <summary>move_set: moves something by the current move, up to a place, and sets bits when it is there.</summary>
    private void MoveTowards(ushort[] w, int flags)
    {
        uint moving = PositionOf(Selector(flags)), variable = Variables + (uint)((sbyte)(w[2] >> 8) * 2);
        int end = Selector(w[1] & 0xFF), from = Selector(w[2] & 0xFF);
        if (moving == 0)
            return;
        if (end == from)
        {
            ScenePoint place = _memory.ReadPoint(moving), move = ReadMove();
            _memory.WritePoint(moving, new ScenePoint(place.X + move.X, place.Y + move.Y, place.Z + move.Z));
            return;
        }

        uint endPlace = PositionOf(end), fromPlace = PositionOf(from);
        if (endPlace == 0 || fromPlace == 0)
            return;

        bool arrived = true;
        for (uint axis = 0; axis < 3; axis++)
        {
            short goal = _memory.ReadS16(endPlace + axis * 2), origin = _memory.ReadS16(fromPlace + axis * 2);
            int step = _memory.ReadS32(Move + axis * 4);
            uint place = moving + axis * 2;
            if (goal == _memory.ReadS16(place) || step == 0)
                continue;
            if (goal == origin)
            {
                _memory.WriteU16(place, goal);
                continue;
            }

            short moved = (short)(_memory.ReadS16(place) + (short)step);
            _memory.WriteU16(place, moved);
            // The goal may have moved with the object itself, so it is read again.
            goal = _memory.ReadS16(endPlace + axis * 2);
            if (((goal - origin) ^ (goal - moved)) < 0)
                _memory.WriteU16(place, _memory.ReadU16(endPlace + axis * 2));
            else
                arrived = false;
        }

        _memory.WriteU16(variable, (_memory.ReadU16(variable) & ~w[3]) | (arrived ? w[3] : 0));
        if (arrived && w[1] >> 8 != 0)
            _memory.WritePoint(moving, _memory.ReadPoint(fromPlace));

        int Selector(int value) => (value & 0x40) != 0 ? Variable(value & 0xF) : (sbyte)value;
    }

    /// <summary>utylty: 1 turns something towards the eye, 2 along a line, 3 pushes the teammates out of the way.</summary>
    private void Utility(uint at, ushort[] w, int flags)
    {
        switch (flags)
        {
            case 1:
                FaceEye(PositionOf(w[1] >> 8), AnglesOf(w[1] & 0xFF));
                break;
            case 2:
            {
                uint from = PositionOf(w[1] & 0xFF), to = PositionOf(w[1] >> 8), angles = AnglesOf(w[2] & 0x1F);
                if (from == 0 || to == 0 || angles == 0)
                    break;
                ScenePoint a = _memory.ReadPoint(from), b = _memory.ReadPoint(to);
                int dx = b.X - a.X, dz = b.Z - a.Z;
                _memory.WriteU16(angles + 2, _memory.ReadU16(angles + 2) - SceneMath.QuarterTurn);
                _memory.WriteU16(angles + 4, _math.Atan2(b.Y - a.Y, _math.SquareRoot(unchecked(dx * dx + dz * dz))));
                break;
            }
            case 3:
                PushTeammates(w[1]);
                break;
            default:
                throw Unsupported(at, $"the utility {flags} is not used by any scene of the disc");
        }
    }

    private void FaceEye(uint place, uint angles)
    {
        if (place == 0 || angles == 0)
            return;

        ScenePoint shown = _memory.ReadPoint(ShownAngles), at = _memory.ReadPoint(place);
        SceneMatrix view = _math.Rotation(shown.X, shown.Y, shown.Z);
        SceneVector offset = view.Rotate(0, (short)_memory.ReadS32(ShownTarget + 4), 0);
        SceneVector eye = view.RotateBack(offset.X, offset.Y, offset.Z + _memory.ReadS32(ShownDistance));
        int x = at.X - _memory.ReadS32(ShownTarget), y = -at.Y - eye.Y, z = -(at.Z - _memory.ReadS32(ShownTarget + 8)) - eye.Z;
        _memory.WritePoint(angles, new ScenePoint(
            _math.Atan2(-y, z), _math.Atan2(-x - eye.X, _math.SquareRoot(unchecked(z * z + y * y))), 0));
    }

    private void PushTeammates(ushort skipped)
    {
        if (_roles[0] == 0)
            return;

        int yaw = _memory.ReadU16(_roles[0] + FighterAngles + 2) & SceneMath.AngleMask;
        for (int role = 1; role < RoleCount; role++)
        {
            if (role == TargetRole)
                continue;
            if ((skipped & 0xF) == role)
            {
                skipped = (ushort)((short)skipped >> 4);
                continue;
            }

            if (_roles[role] == 0)
                continue;
            uint place = _roles[role] + FighterPosition, angles = _roles[role] + FighterAngles;
            SceneVector push = Forward(angles, 0, PushSide(yaw, _memory.ReadU16(angles + 2) & SceneMath.AngleMask), 0x10);
            _memory.WriteU16(place, _memory.ReadS16(place) + push.X);
            _memory.WriteU16(place + 4, _memory.ReadS16(place + 4) + push.Z);
        }

        // Away from the line of the attacker, by how far from it the teammate looks.
        static int PushSide(int attacker, int teammate)
        {
            int side = teammate < attacker ? 1 : -1, difference = Math.Abs(attacker - teammate), push = 0x800;
            if (difference < 0x100)
                push = side > 0 ? 0x400 : 0xC00;
            if (difference > 0xF00)
                push += side * 0x400;
            return difference switch
            {
                > 0x700 and < 0x800 => push + side * 0x400,
                >= 0x800 and < 0x900 => push - side * 0x400,
                _ => push,
            };
        }
    }

    /// <summary>eye_set: the camera reaches a place in 16 steps; the first call only sets the goal.</summary>
    private void MoveCamera(ushort[] w, int flags)
    {
        if ((flags & 0x80) == 0)
        {
            uint place = PositionOf(w[1] & 0xFF), angles = AnglesOf((sbyte)(w[1] >> 8));
            if (place == 0 || angles == 0)
                return;
            _camera.Aim(_memory, place, angles, Value(w[2], (flags & 1) != 0), Value(w[3], (flags & 2) != 0), Value(w[4], (flags & 4) != 0));
            return;
        }

        _camera.Step(_memory);
    }

    /// <summary>FUN_8003F994.</summary>
    private sealed class CameraMove
    {
        private const int Steps = 16;
        private int _x, _y, _z, _distance, _yaw, _pitch, _left;
        private short _stepX, _stepY, _stepZ, _stepDistance, _stepYaw, _stepPitch;

        public void Aim(SceneMemory memory, uint place, uint angles, int yawOffset, int distance, int pitch)
        {
            int x = memory.ReadS32(CameraTarget), y = memory.ReadS32(CameraTarget + 4), z = memory.ReadS32(CameraTarget + 8);
            ScenePoint goal = memory.ReadPoint(place), camera = memory.ReadPoint(CameraAngles);
            _stepX = (short)(goal.X - x);
            _stepY = (short)(-y - goal.Y);
            _stepZ = (short)(goal.Z - z);
            (_x, _y, _z) = (x * Steps, y * Steps, z * Steps);
            _yaw = camera.Y * Steps;
            int turn = (memory.ReadS16(angles + 2) + camera.Y - yawOffset) & SceneMath.AngleMask;
            _stepYaw = (short)(turn > SceneMath.HalfTurn ? turn ^ 0xF000 : turn);
            _stepDistance = (short)(distance - memory.ReadS32(CameraDistance));
            _distance = memory.ReadS32(CameraDistance) * Steps;
            _stepPitch = (short)(pitch - camera.X);
            _pitch = camera.X * Steps;
            _left = Steps;
        }

        public void Step(SceneMemory memory)
        {
            if (_left == 0)
                return;

            _left--;
            memory.WriteS32(CameraTarget, (_x += _stepX) / Steps);
            memory.WriteS32(CameraTarget + 4, (_y += _stepY) / Steps);
            memory.WriteS32(CameraTarget + 8, (_z += _stepZ) / Steps);
            memory.WriteS32(CameraDistance, (_distance += _stepDistance) / Steps);
            memory.WriteU16(CameraAngles + 2, ((_yaw -= _stepYaw) & 0xFFF0) >> 4);
            memory.WriteU16(CameraAngles, (_pitch += _stepPitch) / Steps);
        }
    }

    /// <summary>anm_set: starts a state of a fighter, and sets bits of a variable when it is over or after some loops.</summary>
    private void SetState(ushort[] w, int flags)
    {
        if ((flags & 0x80) != 0)
        {
            CheckStateWaits();
            return;
        }

        int role = flags & 0xF;
        if ((flags & 0x20) != 0)
            role = Variable(role);
        uint wait = (uint)((flags & 0x10) + (w[2] >> 12) + 0x40) + (uint)(short)(w[1] & 0xFF00) + ((uint)(w[2] & 0xFF) << 16) + ((uint)(w[2] & 0xF00) << 16);
        _memory.WriteU32(StateWaits + (uint)role * 4, wait);
        _memory.WriteU16(StateMasks + (uint)role * 2, w[3]);
        _memory.WriteU8(_roles[role] + FighterState, w[1] & 0xFF);
        _memory.WriteU16(_roles[role] + 4, 0);
    }

    private void CheckStateWaits()
    {
        for (uint role = 0; role < RoleCount; role++)
        {
            uint at = StateWaits + role * 4, wait = _memory.ReadU32(at), fighter = _roles[role];
            if ((wait & 0x40) != 0)
            {
                _memory.WriteU32(at, wait - 0x20);
                continue;
            }

            if ((wait & 0x20) == 0)
                continue;

            int frame = _memory.ReadU16(fighter + 4);
            if ((wait & 0x10) == 0)
            {
                if (frame != 0)
                    continue;
            }
            else
            {
                if (frame != ((wait >> 8) & 0xFF))
                    continue;
                _memory.WriteU16(fighter + 4, (int)(wait >> 16) & 0xFF);
                if (wait >> 24 == 0)
                {
                    RaiseBits();
                    continue;
                }

                wait -= 0x1000000;
                _memory.WriteU32(at, wait);
                if (wait >> 24 != 0)
                    continue;
            }

            RaiseBits();
            _memory.WriteU8(fighter + FighterState, 0);
            _memory.WriteU32(at, 0);

            void RaiseBits() => RaiseVariable((int)(wait & 0xF), _memory.ReadU16(StateMasks + role * 2));
        }
    }

    private void SetFighterDepth(ushort[] w, int flags)
    {
        uint fighter = _roles[flags & 7];
        short value = Value(w[1], (flags & 8) != 0);
        _memory.WriteS32(fighter + FighterDepth, (flags & 0x10) != 0 ? value : ScreenDepths - _memory.ReadS32(fighter + 0x13C) - value);
    }

    private void SetFighterTint(ushort[] w, int flags)
    {
        int operations = w[1], role = (flags & 1) != 0 ? Variable(w[2] & 7) : w[2] & 7;
        uint tint = _roles[role] + FighterTint;
        Channel(0, operations & 0x1F, w[2] >> 8);
        Channel(1, (operations >> 5) & 0x1F, w[3] & 0xFF);
        Channel(2, (operations >> 10) & 0x1F, w[3] >> 8);

        void Channel(uint channel, int operation, int value) => _memory.WriteU8(tint + channel, Math.Clamp(
            (int)Operate(_memory.ReadU8(tint + channel), operation & 0xF, (operation & 0x10) != 0 ? Variable(value) : value), 0, 0xFF));
    }

    /// <summary>eff_set: starts, changes or stops an effect of the battle.</summary>
    private void SetEffect(ushort[] w, int flags)
    {
        if ((flags & 0x80) != 0)
        {
            uint slot = EffectSlots + (uint)(flags & 0xF) * 4, stopped = _memory.ReadU32(slot);
            if (stopped == 0)
                return;
            int stop = (flags & 0x40) != 0 ? 4 : 0;
            if ((flags & 0x20) != 0)
                stop |= 2;
            else if ((flags & 0x10) != 0)
                stop |= 1;
            _memory.WriteU16(stopped + 0x50, _memory.ReadU16(stopped + 0x50) | stop);
            if ((stop & 3) != 0)
                _memory.WriteU32(slot, 0);
            return;
        }

        int number = w[1] & 0xFF, index = ((flags & 0x10) != 0 ? Variable(flags & 0xF) : flags) & 0xF;
        uint at = EffectSlots + (uint)index * 4, effect = _memory.ReadU32(at);
        if (effect == 0)
        {
            uint origin = PositionOf(w[1] >> 8);
            if (origin == 0)
                return;
            effect = CreateTask(number, TaskKind.Effect);
            _memory.WritePoint(effect + 0x3C, _memory.ReadPoint(origin));
            _memory.WriteU32(effect + 0xC, effect + 0x48);
            _memory.WriteU32(effect + 0x48, effect + 0x10);
            _memory.WriteU32(effect + 0x4C, effect + 0x3C);
            _memory.WriteU32(effect + 0x58, at);
            _memory.WriteU32(at, effect);
        }
        else if ((flags & 0x40) == 0)
        {
            return;
        }
        else
        {
            int task = _tasks.FindIndex(candidate => candidate.Address == effect);
            _tasks[task] = _tasks[task] with { Number = number };
        }

        _streams.Start(effect, EffectTable, number);
        _memory.WriteU16(effect + 0x50, flags & 0x20);
        _memory.WriteU16(effect + 0x52, w[2]);
    }

    /// <summary>att_set: tests the current move against the fighters or the ground, and says in a variable who it hits.</summary>
    private void Attack(ushort[] w, int flags)
    {
        uint origin = PositionOf(w[1] & 0xFF);
        if (origin == 0)
            return;

        bool fighters = (flags & 1) != 0;
        ScenePoint place = _memory.ReadPoint(origin), move = ReadMove();
        SceneHitTest.Hit? result = fighters ? _hits.AgainstFighters(place, move) : _hits.AgainstGround(place, move);
        if (result is not { } hit)
            return;

        int variable = (w[1] >> 8) & 0xF, bits = w[2];
        if (!fighters)
        {
            bits <<= 1;
        }
        else
        {
            int role = Array.IndexOf(_roles, hit.Node - FighterNode);
            bits <<= role;
        }

        RaiseVariable(variable, bits);
        if ((flags & 0x10) == 0)
            return;
        for (uint axis = 0; axis < 3; axis++)
            _memory.WriteU32(Move + axis * 4, 0);
        _memory.WritePoint(origin, hit.Place);
    }

    /// <summary>hitz_set: says in a variable which fighters are within a radius.</summary>
    private void FindWithin(ushort[] w, int flags)
    {
        int radius = (ushort)Value(w[1], ((w[2] >> 8) & 1) != 0), variable = w[2] & 0xFF;
        uint center = PositionOf(flags);
        if (center == 0)
            return;
        ScenePoint place = _memory.ReadPoint(center);
        for (int role = 0; role < RoleCount; role++)
        {
            if (_roles[role] != 0 && _hits.IsWithin(_roles[role] + FighterNode, place, radius))
                RaiseVariable(variable, w[3] << role);
        }
    }

    /// <summary>ch_dan_set: throws a projectile, then says in a variable what it hit.</summary>
    private void Throw(ushort[] w, int flags)
    {
        if ((flags & 0x80) == 0)
        {
            uint origin = PositionOf(w[1] & 0xFF), angles = AnglesOf(w[1] >> 8);
            if (origin != 0 && angles != 0)
                CreateProjectile(origin, angles, w[2], flags);
            return;
        }

        int variable = w[1] & 0xFF, selector = w[1] >> 8;
        uint place = PositionOf((selector & 0x40) != 0 ? Variable(selector & 0x3F) : selector);
        if (place == 0)
            return;
        WriteVariable(variable, Variable(variable) & ~(w[2] * 0x7F));
        if (_projectileHit == 0)
            return;

        int role = Array.IndexOf(_roles, _projectileHit - FighterNode);
        RaiseVariable(variable, _memory.ReadU32(_projectileHit + 0xC) == SceneHitTest.GroundOwner ? w[2] : w[2] << (role + 1));
        _memory.WritePoint(place, _memory.ReadPoint(_projectileHit + 0x2C));
        _projectileHit = 0;
    }

    /// <summary>CreateAttackEventTask @ 0x80043598.</summary>
    private void CreateProjectile(uint origin, uint angles, int speed, int number)
    {
        uint record = CreateTask(number, TaskKind.Projectile);
        _memory.WritePoint(record + 0x40, _memory.ReadPoint(origin));
        _memory.WritePoint(record + 0x48, _memory.ReadPoint(angles));
        _memory.WriteU16(record + 0x7C, speed);
        _memory.WriteU32(record + 0x78, 0x4000000);
        BindEvent(record);
        _streams.Start(record, EffectTable, number);
    }

    private void PlaySound(SceneSoundKind kind, ushort[] w, int flags)
    {
        int channel = (flags & 0x80) != 0 ? Variable(flags & 0xF) : flags, volume = (w[1] & 0x8000) != 0 ? Variable((w[1] >> 8) & 0xF) : w[1] >> 8;
        if (channel == _volumeChannel)
            _volumeStep = _volumeChannel = _volume = _volumeEnd = 0;
        _step.Sounds.Add(new SceneSoundEvent(kind, channel, w[1] & 0xFF, volume));
    }

    private int _volumeStep, _volumeChannel, _volume, _volumeEnd;

    private void SetVolume(ushort[] w)
    {
        int step = (sbyte)(((w[0] >> 11) ^ 0x10) - 0x10), start = w[1] & 0xFF, end = w[1] >> 8;
        _volumeChannel = (w[0] >> 8) & 7;
        _volume = (byte)((start & 0x80) != 0 ? Variable(start & 0xF) : start);
        _volumeEnd = (byte)((end & 0x80) != 0 ? Variable(end & 0xF) : end);
        _volumeStep = step;
        _step.Sounds.Add(new SceneSoundEvent(SceneSoundKind.Volume, _volumeChannel, 0, _volume, step, _volumeEnd));
    }

    /// <summary>The end of a ramp is found by the reader of the recording; here only the state is kept.</summary>
    private void StepVolume()
    {
        if (_volumeStep == 0)
            return;
        int volume = _volume + _volumeStep;
        if (_volumeStep < 0 ? volume <= _volumeEnd : volume >= _volumeEnd)
        {
            volume = _volumeEnd;
            _volumeStep = 0;
        }

        _volume = (byte)volume;
    }

    private void Voice(ushort[] w, int flags)
    {
        switch (flags & 0xC0)
        {
            case 0x00:
                // A line is ignored until the one before it is over (StartVoiceClipStream @ 0x8005FF5C).
                if (IsVoiceBusy())
                    break;
                (_voice, _voiceState) = (w[1] & 0x7FFF, VoiceState.Loaded);
                _step.Sounds.Add(new SceneSoundEvent(SceneSoundKind.VoiceLoad, 0, _voice, 0));
                break;
            case 0x40:
                RaiseWhen(SceneVoiceWait.Loaded);
                break;
            case 0x80:
                if (_voiceState != VoiceState.Loaded)
                    break;
                (_voiceState, _voiceEnd) = (VoiceState.Playing, StepCount + VoiceSteps(_voice));
                _step.Sounds.Add(new SceneSoundEvent(SceneSoundKind.VoicePlay, 0, _voice, 0));
                break;
            default:
                RaiseWhen(SceneVoiceWait.Finished);
                break;
        }

        void RaiseWhen(SceneVoiceWait wait)
        {
            bool isReady = IsVoiceReady?.Invoke(new SceneVoicePoll(wait, _voice, flags & 0xF, w[1]))
                ?? (wait == SceneVoiceWait.Loaded ? _voiceState == VoiceState.Loaded : !IsVoiceBusy());
            if (isReady)
                RaiseVariable(flags & 0xF, w[1]);
        }
    }

    // A line keeps its place from its loading to the end of its sound, whether or not it has started (UpdateSound @ 0x8005DA78).
    private bool IsVoiceBusy()
    {
        if (_voiceState == VoiceState.Playing && StepCount >= _voiceEnd)
            _voiceState = VoiceState.None;
        return _voiceState != VoiceState.None;
    }

    private enum VoiceState
    {
        None,
        Loaded,
        Playing,
    }

    private VoiceState _voiceState;
    private int _voice, _voiceEnd;

    private void CharacterVoice(ushort[] w, int flags)
    {
        switch (flags & 0xC0)
        {
            case 0x00:
                _step.Sounds.Add(new SceneSoundEvent(SceneSoundKind.CharacterVoice, 0, _characters[0], 0));
                break;
            case 0x40:
                _step.Sounds.Add(new SceneSoundEvent(SceneSoundKind.CharacterVoicePlay, 0, _characters[0], 0));
                break;
            case 0x80:
                if (IsVoiceReady?.Invoke(new SceneVoicePoll(SceneVoiceWait.CharacterFinished, _characters[0], flags & 0xF, w[1])) ?? true)
                    RaiseVariable(flags & 0xF, w[1]);
                break;
        }
    }
}
