using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Finds what a blast meets on its way.</summary>
public interface IKiBlastContacts
{
    /// <summary>The first contact between two places, or null when the way is free.</summary>
    /// <param name="ignored">The fighters the blast goes through.</param>
    KiBlastContact? Find(Vector3 from, Vector3 to, SeatSet ignored);
}

/// <summary>What a blast meets.</summary>
/// <param name="Fighter">The seat of the fighter, or null for the ground or the stage.</param>
/// <param name="Fraction">How much of the way was free, from 0 to 1.</param>
public readonly record struct KiBlastContact(int? Fighter, float Fraction);

/// <summary>Some of the seats of a battle.</summary>
public readonly record struct SeatSet
{
    private readonly int _seats;

    private SeatSet(int seats)
    {
        _seats = seats;
    }

    public static SeatSet Team(int team)
    {
        var seats = new SeatSet();
        for (int seat = 0; seat < Contracts.BattleSeats.Count; seat++)
        {
            if (Contracts.BattleSeats.TeamOf(seat) == team)
                seats = seats.With(seat);
        }

        return seats;
    }

    public bool Contains(int seat) => (_seats >> seat & 1) != 0;

    public SeatSet With(int seat) => new(_seats | 1 << seat);
}
