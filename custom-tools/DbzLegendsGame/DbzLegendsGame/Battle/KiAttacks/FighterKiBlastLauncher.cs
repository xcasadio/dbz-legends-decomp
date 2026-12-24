using CasaEngine.Framework.Gameplay;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Sends the blasts of one fighter from its hand towards the opponent it faces now.</summary>
public sealed class FighterKiBlastLauncher : IKiBlastLauncher
{
    private readonly int _seat;
    private readonly KiAttackSettings _settings;
    private readonly FighterKiAttackStats _stats;
    private readonly Func<int, FighterSnapshot> _stateOf;
    private readonly Func<float> _time;
    private readonly KiBlastField _field;
    private readonly GameplayEventBus _events;
    private Vector3 _facing = Vector3.Forward;

    /// <param name="stateOf">What everyone can see of the fighter of a seat.</param>
    /// <param name="time">The time of the battle now.</param>
    public FighterKiBlastLauncher(
        int seat, KiAttackSettings settings, FighterKiAttackStats stats, Func<int, FighterSnapshot> stateOf, Func<float> time, KiBlastField field, GameplayEventBus events)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(stats);
        ArgumentNullException.ThrowIfNull(stateOf);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(events);
        _seat = seat;
        _settings = settings;
        _stats = stats;
        _stateOf = stateOf;
        _time = time;
        _field = field;
        _events = events;
    }

    /// <summary>Where the hand that shoots is now.</summary>
    public Vector3 Hand => Aim(Vector3.Zero).Position;

    public void Release(float charge, int shots) => _events.Publish(new ShotsRequested(_time(), _seat, charge, shots));

    public void Launch(in KiBlastShot shot) => _field.Launch(_seat, _stats.Power, Aim(shot.AimOffset), shot.Age, _time());

    private KiBlastAim Aim(Vector3 offset)
    {
        FighterSnapshot shooter = _stateOf(_seat);
        Vector3 opponent = _stateOf(shooter.Target).Position;
        // An opponent right above or below keeps the last heading.
        Vector3 way = opponent - shooter.Position;
        if (way.X != 0 || way.Z != 0)
            _facing = Vector3.Normalize(new Vector3(way.X, 0, way.Z));

        return KiBlastAim.At(_settings, _stats, shooter.Position, _facing, opponent, offset);
    }
}
