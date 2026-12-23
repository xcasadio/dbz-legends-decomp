using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>What made a blast disappear.</summary>
public enum KiBlastEnd
{
    None,
    TimeOver,
    Stage,
    Fighter,
}

/// <summary>
/// A blast in flight. It goes straight on, and looks for contacts all along its way: it crosses nobody, whatever the length of
/// an update. It can be launched again once it is over.
/// </summary>
public sealed class KiBlastProjectile
{
    private readonly KiAttackSettings _settings;
    private readonly IKiBlastContacts _contacts;
    private readonly IHitResolver _hits;
    private readonly Random _random;
    private float _power;
    private SeatSet _ignored;

    public KiBlastProjectile(KiAttackSettings settings, IKiBlastContacts contacts, IHitResolver hits, Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(hits);
        ArgumentNullException.ThrowIfNull(random);
        _settings = settings;
        _contacts = contacts;
        _hits = hits;
        _random = random;
    }

    public bool IsFlying { get; private set; }

    /// <summary>Why the last flight ended.</summary>
    public KiBlastEnd End { get; private set; }

    /// <summary>The seat of the fighter it comes from.</summary>
    public int Shooter { get; private set; }

    /// <summary>Where it is, or where it disappeared.</summary>
    public Vector3 Position { get; private set; }

    /// <summary>A unit vector.</summary>
    public Vector3 Direction { get; private set; }

    /// <summary>How long it has flown, in seconds.</summary>
    public float Age { get; private set; }

    /// <param name="direction">A unit vector.</param>
    /// <param name="power">What it adds to POWER BALANCE, before the rules of the blows.</param>
    public void Launch(int shooter, float power, Vector3 position, Vector3 direction)
    {
        Shooter = shooter;
        _power = power;
        _ignored = SeatSet.Team(BattleSeats.TeamOf(shooter));
        Position = position;
        Direction = direction;
        Age = 0;
        End = KiBlastEnd.None;
        IsFlying = true;
    }

    /// <summary>Makes it disappear without an effect.</summary>
    public void Stop() => IsFlying = false;

    /// <param name="time">The time of the battle at the start of the update, in seconds.</param>
    public void Update(float seconds, float time)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (!IsFlying)
            return;

        float left = Math.Min(seconds, _settings.BlastSeconds - Age);
        // Asked again at the next update: a fighter who cannot be touched now may be a little later.
        SeatSet passed = _ignored;
        while (IsFlying && left > 0)
        {
            Vector3 way = Direction * _settings.BlastSpeed * left;
            KiBlastContact? contact = _contacts.Find(Position, Position + way, passed);
            float flown = contact is { } found ? left * found.Fraction : left;
            Position += Direction * _settings.BlastSpeed * flown;
            Age += flown;
            time += flown;
            left -= flown;
            if (contact is null)
                break;

            if (contact.Value.Fighter is not { } target)
                Finish(KiBlastEnd.Stage);
            else
                passed = passed.With(Meet(target, time));
        }

        if (IsFlying && Age >= _settings.BlastSeconds)
            Finish(KiBlastEnd.TimeOver);
    }

    private int Meet(int target, float time)
    {
        switch (_hits.RespondToKiBlast(Shooter, target))
        {
            case KiBlastResponse.Hit:
                // First, because the answer to the blow can stop every blast.
                Finish(KiBlastEnd.Fighter);
                _hits.Resolve(new HitRequest(Shooter, target, FighterAction.Shoot, Position, time, Power: _power));
                break;
            case KiBlastResponse.Deflect:
                Direction = Deflected(Direction);
                // It may leave through the fighter who deflects it.
                _ignored = _ignored.With(target);
                break;
        }

        return target;
    }

    private void Finish(KiBlastEnd end)
    {
        End = end;
        IsFlying = false;
    }

    /// <summary>The slope and the heading turn, each by its own angle.</summary>
    private Vector3 Deflected(Vector3 direction)
    {
        double slope = Math.Asin(Math.Clamp(direction.Y, -1, 1)) + Turn();
        double heading = Math.Atan2(direction.X, direction.Z) + Turn();
        return new Vector3(
            (float)(Math.Cos(slope) * Math.Sin(heading)), (float)Math.Sin(slope), (float)(Math.Cos(slope) * Math.Cos(heading)));
    }

    private double Turn() => (_random.NextDouble() * 2 - 1) * _settings.MaximumDeflectionDegrees * Math.PI / 180;
}
