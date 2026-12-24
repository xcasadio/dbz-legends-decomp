namespace DbzLegendsConverter;

/// <summary>
/// The hit tests of the scenes (FUN_800438C0 and its callers): a move against the hulls of the fighters, or against the
/// ground. A node is the hit record of a fighter: +0xC its owner, +0x10 its hull, +0x14 and +0x16 its cell, +0x1C its place.
/// </summary>
public sealed class SceneHitTest
{
    public const uint FighterHull = 0x80101BA4;
    private const uint GroundHull = 0x80082D74, GroundNode = 0x80082DE8;
    private const int CellSize = 512, Reach = 0x401;

    private readonly SceneMemory _memory;
    private readonly SceneMath _math;

    public SceneHitTest(SceneMemory memory, SceneMath math)
    {
        _memory = memory;
        _math = math;
        memory.WriteU32(GroundNode + 0xC, GroundOwner);
        memory.WriteU32(GroundNode + 0x10, GroundHull);
        memory.WriteU16(GroundNode + 0x1E, 0);
    }

    public const uint GroundOwner = 0xFFFFFFFF;

    /// <summary>The fighters to hit, the last one updated first.</summary>
    public List<uint> Fighters { get; } = [];

    /// <summary>A move from <paramref name="origin"/> hit <see cref="Node"/> at <see cref="Place"/>.</summary>
    public readonly record struct Hit(uint Node, ScenePoint Place, int Distance);

    public void UpdateCell(uint node)
    {
        _memory.WriteU16(node + 0x14, Cell(_memory.ReadS16(node + 0x1C)));
        _memory.WriteU16(node + 0x16, Cell(_memory.ReadS16(node + 0x20)));

        static int Cell(short value) => value >> 9 < -0x40 ? (value >> 9) + 0x80 : value >> 9;
    }

    public Hit? AgainstFighters(ScenePoint origin, ScenePoint move, IEnumerable<uint>? nodes = null)
    {
        var best = new Best(move);
        foreach (uint node in nodes ?? Fighters)
            Test(node, origin, move, ref best);
        return best.Result(_math);
    }

    /// <summary>The ground is a square of one cell, moved under each cell the move goes through.</summary>
    public Hit? AgainstGround(ScenePoint origin, ScenePoint move)
    {
        int slopeZ = 0, slopeX = 0;
        if (move.X * move.Z != 0)
        {
            slopeZ = (move.Z << 16) / move.X;
            slopeX = (move.X << 16) / move.Z;
        }

        short endX = EndCell(origin.X, move.X), endZ = EndCell(origin.Z, move.Z);
        short cellX = StartCell(origin.X), cellZ = StartCell(origin.Z);
        int stepX = Math.Sign(move.X), stepZ = Math.Sign(move.Z);
        short walkX = origin.X, walkZ = origin.Z;
        var best = new Best(move);
        for (int guard = 0; guard < 4096; guard++)
        {
            _memory.WriteU16(GroundNode + 0x1C, (cellX << 9) + CellSize / 2);
            _memory.WriteU16(GroundNode + 0x20, (cellZ << 9) + CellSize / 2);
            Test(GroundNode, origin, move, ref best);
            if (best.Node != 0 || (stepX | stepZ) == 0 || (cellX == endX && cellZ == endZ))
                return best.Result(_math);

            short toEdgeX = ToEdge(walkX, stepX), toEdgeZ = ToEdge(walkZ, stepZ);
            if (stepX == 0)
            {
                walkZ += toEdgeZ;
                cellZ += (short)stepZ;
            }
            else if (stepZ == 0)
            {
                walkX += toEdgeX;
                cellX += (short)stepX;
            }
            else
            {
                short acrossX = (short)(toEdgeZ * slopeX / 0x10000), acrossZ = (short)(toEdgeX * slopeZ / 0x10000);
                int sizeX = Math.Abs(acrossX), sizeZ = Math.Abs(acrossZ);
                // On a tie the original goes through both edges at once.
                bool byZ, byX;
                if (sizeZ < sizeX)
                {
                    byX = toEdgeZ * stepZ >= sizeZ;
                    byZ = !byX || toEdgeZ * stepZ == sizeZ;
                }
                else
                {
                    byZ = toEdgeX * stepX >= sizeX;
                    byX = !byZ || toEdgeX * stepX == sizeX;
                }

                walkX += byX ? toEdgeX : acrossX;
                walkZ += byZ ? toEdgeZ : acrossZ;
                if (byX && cellX != endX)
                    cellX += (short)stepX;
                if (byZ && cellZ != endZ)
                    cellZ += (short)stepZ;
            }

            if (cellX < -0x40)
                cellX += 0x80;
            if (cellZ < -0x40)
                cellZ += 0x80;
        }

        throw new InvalidDataException("The move of a hit test never reaches its last cell.");
    }

    private static short StartCell(short value)
    {
        int cell = value >> 9;
        return (short)(cell < -0x40 ? cell + 0x80 : cell);
    }

    private static short EndCell(short start, short move)
    {
        if ((short)(start + move) >= 0)
            return (short)((short)(start + move) / CellSize);
        int cell = (start + move - 0x1FF) / CellSize;
        return (short)((short)cell < -0x40 ? cell + 0x80 : cell);
    }

    private static short ToEdge(short walk, int step)
    {
        int inside = walk - walk / CellSize * CellSize;
        if (step > 0)
            return (short)(walk < 0 ? inside == 0 ? CellSize : -inside : CellSize - inside);
        return (short)(walk < 0 ? inside != 0 ? -CellSize - 1 - inside : -1 : -1 - inside);
    }

    private struct Best(ScenePoint move)
    {
        public uint Node;
        public int Ratio = 0x7FFF;
        public int Distance = move.X * move.X + move.Y * move.Y + move.Z * move.Z;
        public ScenePoint Place;

        public readonly Hit? Result(SceneMath math) => Node == 0 ? null : new Hit(Node, Place, math.SquareRoot(Distance));
    }

    private void Test(uint node, ScenePoint origin, ScenePoint move, ref Best best)
    {
        int x = Near(_memory.ReadS16(node + 0x1C), origin.X, move.X);
        int z = Near(_memory.ReadS16(node + 0x20), origin.Z, move.Z);
        int y = _memory.ReadS16(node + 0x1E);
        if (Math.Abs(origin.X - x) >= Reach || Math.Abs(origin.Z - z) >= Reach || Math.Abs(origin.Y - y) >= Reach)
            return;

        uint face = _memory.ReadU32(node + 0x10);
        int faces = _memory.ReadS16(face);
        face += 2;
        for (int i = 0; i < faces; i++, face += 0x38)
        {
            unchecked
            {
                int vertices = _memory.ReadS16(face);
                int nx = _memory.ReadS16(face + 2), ny = _memory.ReadS16(face + 4), nz = _memory.ReadS16(face + 6);
                int plane = -(nx * (_memory.ReadS16(face + 8) + x) + ny * (_memory.ReadS16(face + 16) + y) + nz * (_memory.ReadS16(face + 24) + z));
                int side = nx * origin.X + ny * origin.Y + nz * origin.Z + plane;
                int speed = nx * move.X + ny * move.Y + nz * move.Z;
                if (side < 0 || speed >= 0 || !Inside(face, vertices, origin, move, x, y, z))
                    continue;

                int ratio = -side / speed;
                if (best.Ratio < ratio)
                    continue;

                int hitX = origin.X + move.X * -side / speed, hitY = origin.Y + move.Y * -side / speed, hitZ = origin.Z + move.Z * -side / speed;
                int distance = (hitX - origin.X) * (hitX - origin.X) + (hitY - origin.Y) * (hitY - origin.Y) + (hitZ - origin.Z) * (hitZ - origin.Z);
                if (best.Distance < distance)
                    continue;

                best.Node = node;
                best.Ratio = ratio;
                best.Distance = distance;
                best.Place = new ScenePoint(hitX, hitY, hitZ);
            }
        }
    }

    private bool Inside(uint face, int vertices, ScenePoint origin, ScenePoint move, int x, int y, int z)
    {
        for (uint i = 0; i < vertices; i++)
        {
            uint at = face + i * 2;
            int ex = _memory.ReadS16(at + 32), ey = _memory.ReadS16(at + 40), ez = _memory.ReadS16(at + 48);
            int value = unchecked(
                (ez * move.Y - ey * move.Z) * (origin.X - (_memory.ReadS16(at + 8) + x))
                + (ex * move.Z - ez * move.X) * (origin.Y - (_memory.ReadS16(at + 16) + y))
                + (ey * move.X - ex * move.Y) * (origin.Z - (_memory.ReadS16(at + 24) + z)));
            if (value < 0)
                return false;
        }

        return true;
    }

    /// <summary>The place of a node, on the side of the loop of the world where the move goes.</summary>
    private static int Near(int place, short origin, short move)
    {
        if (move > 0)
            return origin > 0 && place < 0 ? place + 0x10000 : place;
        return origin < 0 && place > 0 ? place - 0x10000 : place;
    }

    /// <summary>Whether a corner of the hull of a fighter is within a radius (StampHitboxRadius).</summary>
    public bool IsWithin(uint node, ScenePoint center, int radius)
    {
        int cellX = _memory.ReadS16(node + 0x14), cellZ = _memory.ReadS16(node + 0x16);
        if (cellX < Lower(center.X - radius) || cellX > Lower(center.X + radius) || cellZ < Lower(center.Z - radius) || cellZ > Lower(center.Z + radius))
            return false;

        ScenePoint place = _memory.ReadPoint(node + 0x1C);
        uint hull = _memory.ReadU32(node + 0x10);
        int faces = _memory.ReadS16(hull);
        for (uint i = 0, face = hull + 2; i < faces; i++, face += 0x38)
        {
            for (uint corner = 0; corner < _memory.ReadU16(face); corner++)
            {
                uint at = face + corner * 2;
                int dx = _memory.ReadS16(at + 8) + place.X - center.X;
                int dy = _memory.ReadS16(at + 16) + place.Y - center.Y;
                int dz = _memory.ReadS16(at + 24) + place.Z - center.Z;
                if ((short)_math.SquareRoot(unchecked(dx * dx + dy * dy + dz * dz)) <= radius)
                    return true;
            }
        }

        return false;

        static short Lower(int value)
        {
            short cut = (short)value;
            return (short)(cut < 0 ? (cut + 1) / CellSize - 1 : (cut - 1) / CellSize);
        }
    }
}
