using System.Numerics;

namespace DbzLegendsConverter;

/// <summary>Three 32-bit values, before they are cut to 16 bits.</summary>
public readonly record struct SceneVector(int X, int Y, int Z);

/// <summary>A rotation by rows, 4096 = 1.</summary>
public readonly record struct SceneMatrix(
    short M00, short M01, short M02, short M10, short M11, short M12, short M20, short M21, short M22)
{
    public SceneVector Rotate(int x, int y, int z) => new(
        (M00 * x + M01 * y + M02 * z) >> 12,
        (M10 * x + M11 * y + M12 * z) >> 12,
        (M20 * x + M21 * y + M22 * z) >> 12);

    public SceneVector RotateBack(int x, int y, int z) => new(
        (M00 * x + M10 * y + M20 * z) >> 12,
        (M01 * x + M11 * y + M21 * z) >> 12,
        (M02 * x + M12 * y + M22 * z) >> 12);
}

/// <summary>
/// The integer calculations of the scenes, with the tables of VS.EXE, so that every rounding is that of the game.
/// </summary>
public sealed class SceneMath(PsxExecutable executable)
{
    private const uint SinCosAddress = 0x80086930, ArcTangentAddress = 0x80085FAC, SquareRootAddress = 0x800867B0;
    public const int Turn = 4096, AngleMask = Turn - 1, QuarterTurn = Turn / 4, HalfTurn = Turn / 2;

    private readonly short[] _sinCos = executable.File.ReadInt16s(SinCosAddress, Turn * 2, "SinCos");
    private readonly short[] _arcTangent = executable.File.ReadInt16s(ArcTangentAddress, QuarterTurn + 1, "ArcTangent");
    private readonly short[] _squareRoot = executable.File.ReadInt16s(SquareRootAddress, 192, "SquareRoot");

    public int Sin(int angle) => _sinCos[(angle & AngleMask) * 2];

    public int Cos(int angle) => _sinCos[(angle & AngleMask) * 2 + 1];

    public int Atan2(int y, int x)
    {
        if (x == 0 && y == 0)
            return 0;

        bool negativeX = x < 0, negativeY = y < 0;
        x = Math.Abs(x);
        y = Math.Abs(y);
        int angle = y < x
            ? _arcTangent[(y & 0x7FE00000) != 0 ? y / (x >> 10) : (y << 10) / x]
            : QuarterTurn - _arcTangent[(x & 0x7FE00000) != 0 ? x / (y >> 10) : (x << 10) / y];
        if (negativeX)
            angle = HalfTurn - angle;
        return negativeY ? -angle : angle;
    }

    public int SquareRoot(int value)
    {
        int zeros = BitOperations.LeadingZeroCount((uint)value);
        if (zeros == 32)
            return 0;

        int shift = zeros & ~1;
        int index = (shift >= 24 ? value << (shift - 24) : value >> (24 - shift)) - 64;
        return (_squareRoot[index] << ((31 - shift) >> 1)) >> 12;
    }

    public SceneMatrix Rotation(int x, int y, int z)
    {
        int sx = Sin(x), cx = Cos(x), sy = Sin(y), cy = Cos(y), sz = Sin(z), cz = Cos(z);
        int a = (cz * -sy) >> 12, b = (sz * -sy) >> 12;
        return new SceneMatrix(
            (short)((cz * cy) >> 12), (short)-((sz * cy) >> 12), (short)sy,
            (short)(((sz * cx) >> 12) - ((a * sx) >> 12)), (short)(((cz * cx) >> 12) + ((b * sx) >> 12)), (short)-((cy * sx) >> 12),
            (short)(((sz * sx) >> 12) + ((a * cx) >> 12)), (short)(((cz * sx) >> 12) - ((b * cx) >> 12)), (short)((cy * cx) >> 12));
    }

    /// <summary>Turns a vector the way a fighter faces: its angles look along +x when they are 1024 on y (FUN_800461fc).</summary>
    public SceneVector RotateFacing(int x, int y, int z, ScenePoint angles) =>
        Rotation(angles.X & AngleMask, (angles.Y - QuarterTurn) & AngleMask, angles.Z & AngleMask).Rotate((short)x, (short)y, (short)z);

    /// <summary>The angles from one place to another (ComputeYawPitchToTarget). The world is a loop of 65536 units on x and z.</summary>
    public ScenePoint Aim(ScenePoint from, ScenePoint to)
    {
        int dx = Wrap(to.X - from.X), dz = Wrap(to.Z - from.Z);
        int yaw = Atan2((short)dx, (short)dz) & AngleMask;
        int back = Turn - yaw;
        int depth = (-Sin(back) * (short)dx + Cos(back) * (short)dz) >> 12;
        return new ScenePoint(0, yaw, Atan2(to.Y - from.Y, depth) & AngleMask);
    }

    /// <summary>The distance between two places (DistanceBetweenPositions), cut to 16 bits as in the game.</summary>
    public short Distance(ScenePoint a, ScenePoint b)
    {
        int dx = Math.Abs(Wrap(a.X - b.X)), dy = b.Y - a.Y, dz = Math.Abs(Wrap(a.Z - b.Z));
        return (short)SquareRoot(dx * dx + dy * dy + dz * dz);
    }

    private static int Wrap(int difference)
    {
        int size = Math.Abs(difference);
        if (size <= 0x7FFF)
            return difference;
        size = 0xFFFF - size;
        return difference > 0 ? -size : size;
    }
}
