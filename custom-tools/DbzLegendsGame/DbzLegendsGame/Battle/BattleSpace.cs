using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// Where the fighters are in the world, for the blows. It reads the place of each body at the current step: the bodies of the
/// physics follow only once per frame, so a query there would depend on the frame rate.
/// </summary>
public sealed class BattleSpace : IBattleSpace
{
    // With the rounding of the places.
    private const float Margin = 0.01f;
    private const float Size = BattleCollision.FighterSize;

    private readonly SortedList<int, IFighterBody> _bodies = [];

    public void Add(int seat, IFighterBody body)
    {
        ArgumentNullException.ThrowIfNull(body);
        _bodies.Add(seat, body);
    }

    /// <summary>The fighter left the battle: nothing meets it any more.</summary>
    public void Remove(int seat) => _bodies.Remove(seat);

    public bool Touches(int target, Vector3 from, Vector3 to)
    {
        // The blows meet the fighter from its feet to its head.
        Vector3 feet = _bodies[target].Position, half = new(Size / 2 + Margin, 0, Size / 2 + Margin);
        return Meets(new BoundingBox(feet - half - Vector3.Up * Margin, feet + half + Vector3.Up * (Size + Margin)), from, to);
    }

    public int? FighterInWay(int mover, int ignored, Vector3 movement)
    {
        Vector3 from = _bodies[mover].Position;
        foreach ((int seat, IFighterBody body) in _bodies)
        {
            if (seat == mover || seat == ignored)
                continue;
            // Two volumes meet when the centre of one enters the other one made twice as large.
            Vector3 half = new(Size);
            if (Meets(new BoundingBox(body.Position - half, body.Position + half), from, from + movement))
                return seat;
        }

        return null;
    }

    private static bool Meets(in BoundingBox box, Vector3 from, Vector3 to)
    {
        if (box.Contains(from) != ContainmentType.Disjoint)
            return true;
        Vector3 way = to - from;
        float length = way.Length();
        return length > 0 && new Ray(from, way / length).Intersects(box) is { } distance && distance <= length;
    }
}
