using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The shots of one fighter: the charge while the button is held, then blasts one after the other. The number of blasts and
/// the time each one leaves at do not depend on how the time is cut.
/// </summary>
public sealed class KiBlastVolley : IKiBlastVolley
{
    // A charge added up in many small parts can miss a whole number of blasts by a rounding error.
    private const float Tolerance = 1e-4f;

    private readonly KiAttackSettings _settings;
    private readonly FighterKiAttackStats _stats;
    private readonly Func<FighterEnergy> _energyOf;
    private readonly IKiBlastLauncher _launcher;
    private readonly Random _random;
    private State _state;
    private float _chargeSeconds;
    private float _releasedSeconds;
    private int _launched;

    /// <param name="energyOf">Gives the ki of the fighter, which can join the battle after its volley is made.</param>
    public KiBlastVolley(KiAttackSettings settings, FighterKiAttackStats stats, Func<FighterEnergy> energyOf, IKiBlastLauncher launcher, Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(stats);
        ArgumentNullException.ThrowIfNull(energyOf);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(random);
        _settings = settings;
        _stats = stats;
        _energyOf = energyOf;
        _launcher = launcher;
        _random = random;
    }

    private enum State
    {
        Finished,
        Charging,
        Firing,
    }

    public float Charge => Math.Min(_chargeSeconds / _settings.ChargeSeconds, 1);

    public int Shots { get; private set; }

    public bool IsFinished => _state == State.Finished;

    public void Start()
    {
        _state = State.Charging;
        _chargeSeconds = 0;
        _releasedSeconds = 0;
        _launched = 0;
        Shots = 0;
    }

    public void Update(bool isHeld, float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (_state == State.Charging)
        {
            if (isHeld)
            {
                _chargeSeconds = Math.Min(_chargeSeconds + seconds, _settings.ChargeSeconds);
                return;
            }

            _state = State.Firing;
            Shots = Math.Max((int)(_stats.Shots * Charge + Tolerance), _settings.MinimumShots);
        }

        if (_state != State.Firing)
            return;

        _releasedSeconds += seconds;
        // A launch can end the volley: a blast that touches at once may start a scene.
        while (_state == State.Firing && _launched / _settings.ShotsPerSecond <= _releasedSeconds)
        {
            float age = _releasedSeconds - _launched / _settings.ShotsPerSecond;
            _launched++;
            if (_launched == Shots)
                _state = State.Finished;

            // The game lets a volley go on without ki.
            FighterEnergy energy = _energyOf();
            energy.SetKi(energy.Ki - _stats.KiPerShot);
            _launcher.Launch(new KiBlastShot(AimOffset(), age));
        }
    }

    public void Cancel() => _state = State.Finished;

    private Vector3 AimOffset()
    {
        KiBlastSpread spread = _settings.Spreads[0];
        foreach (KiBlastSpread candidate in _settings.Spreads)
        {
            if (candidate.FromSeconds <= _chargeSeconds + Tolerance)
                spread = candidate;
        }

        return new Vector3(Within(spread.Horizontal), Within(spread.Vertical), Within(spread.Horizontal));
    }

    private float Within(float distance) => (_random.NextSingle() * 2 - 1) * distance;
}
