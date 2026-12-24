using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// Finds the fighter a blast meets: its body, from its feet to its head (0x80101BA4). Like the blows (<see cref="BattleSpace"/>),
/// it reads the place of each body at the current step: the bodies of the physics follow only once per frame. The ground is the
/// height 0. The walls of an arena are for the fighters: a blast goes through them.
/// </summary>
public sealed class KiBlastBodyContacts : IKiBlastContacts
{
    private static readonly Vector3 Low = new(-BattleCollision.FighterSize / 2, 0, -BattleCollision.FighterSize / 2);
    private static readonly Vector3 High = new(BattleCollision.FighterSize / 2, BattleCollision.FighterSize, BattleCollision.FighterSize / 2);

    private readonly SortedList<int, IFighterBody> _bodies = [];

    public void Add(int seat, IFighterBody body)
    {
        ArgumentNullException.ThrowIfNull(body);
        _bodies.Add(seat, body);
    }

    public KiBlastContact? Find(Vector3 from, Vector3 to, SeatSet ignored)
    {
        KiBlastContact? first = from.Y >= 0 && to.Y < 0 ? new KiBlastContact(null, from.Y / (from.Y - to.Y)) : null;
        float length = Vector3.Distance(from, to);
        if (length <= 0)
            return first;
        var way = new Ray(from, (to - from) / length);
        for (int i = 0; i < _bodies.Count; i++)
        {
            int seat = _bodies.Keys[i];
            if (ignored.Contains(seat))
                continue;
            Vector3 feet = _bodies.Values[i].Position;
            if (way.Intersects(new BoundingBox(feet + Low, feet + High)) is { } distance && distance <= length
                && (first is not { } found || distance / length < found.Fraction))
            {
                first = new KiBlastContact(seat, distance / length);
            }
        }

        return first;
    }
}
