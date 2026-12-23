using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The form of an aura.</summary>
public enum AuraForm
{
    /// <summary>No aura is visible.</summary>
    None,

    /// <summary>Along the movement of the fighter, with a trail.</summary>
    Motion,

    /// <summary>Around a fighter that stays.</summary>
    Upright,
}

/// <summary>
/// The size, the brightness and the turn of the aura of one fighter over time. Every value comes from the time since the last
/// change, so the result does not depend on how the time is cut.
/// </summary>
public sealed class AuraMotion
{
    private readonly AuraSettings _settings;
    private readonly FighterKiAttackStats _stats;
    private readonly Random _random;
    private AuraPulseStart _pulse;
    private float _pulseSeconds;
    private float _seconds;
    private bool _isLit;

    public AuraMotion(AuraSettings settings, FighterKiAttackStats stats, Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(stats);
        ArgumentNullException.ThrowIfNull(random);
        _settings = settings;
        _stats = stats;
        _random = random;
    }

    public AuraForm Form { get; private set; }

    /// <summary>How much the aura has turned around its axis.</summary>
    public float TurnDegrees { get; private set; }

    /// <summary>The place and the size of the current form.</summary>
    public AuraShape Shape => Form == AuraForm.Motion ? _stats.MotionAura : _stats.UprightAura;

    public float Width => Math.Max(Shape.Width * PulseFactor(_pulse.Speed) + Added(_settings.UprightFadeScale), 0);

    public float Length => Math.Max(Shape.Length * PulseFactor(_pulse.HeightSpeed) + Added(_settings.UprightFadeHeightScale), 0);

    /// <summary>1 shows the colours of the picture.</summary>
    public float Brightness
    {
        get
        {
            if (!_isLit)
                return Math.Max(_settings.FadeBrightness.At(_seconds), 0);
            return IsAppearing ? _settings.MotionAppearBrightness.At(_seconds) : _settings.Brightness;
        }
    }

    /// <summary>The scale of the trail along the movement; 0 when there is none.</summary>
    public float TrailLength => _isLit && Form == AuraForm.Motion && !IsAppearing
        ? Math.Min(_settings.TrailLength.At(_seconds - _settings.MotionAppearSeconds), Shape.Length)
        : 0;

    private bool IsAppearing => Form == AuraForm.Motion && _seconds < _settings.MotionAppearSeconds;

    /// <param name="isLit">The fighter has its aura.</param>
    /// <param name="isMoving">The fighter flies somewhere.</param>
    public void Update(bool isLit, bool isMoving, float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        TurnDegrees = (TurnDegrees + _settings.TurnDegreesPerSecond * seconds) % 360;
        _seconds += seconds;
        _pulseSeconds += seconds;
        if (isLit)
        {
            AuraForm form = isMoving ? AuraForm.Motion : AuraForm.Upright;
            if (!_isLit || form != Form)
                Appear(form);
        }
        else if (_isLit)
        {
            _isLit = false;
            _seconds = 0;
        }
        else if (_seconds >= _settings.FadeSeconds)
        {
            Form = AuraForm.None;
        }
    }

    /// <summary>The start of an advanced attack: the aura of a fighter that stays swells, then comes back to its size.</summary>
    public void Pulse()
    {
        if (!_isLit || Form != AuraForm.Upright)
            return;

        AuraPulseStart weakest = _settings.WeakestAttackPulse, strongest = _settings.StrongestAttackPulse;
        StartPulse(new AuraPulseStart(
            weakest.Factor,
            MathHelper.Lerp(weakest.Speed, strongest.Speed, _random.NextSingle()),
            MathHelper.Lerp(weakest.HeightSpeed, strongest.HeightSpeed, _random.NextSingle())));
    }

    /// <summary>Takes the aura away at once.</summary>
    public void Stop()
    {
        _isLit = false;
        Form = AuraForm.None;
    }

    private void Appear(AuraForm form)
    {
        _isLit = true;
        Form = form;
        _seconds = 0;
        StartPulse(form == AuraForm.Upright ? _settings.UprightAppear : new AuraPulseStart(1, 0, 0));
    }

    private void StartPulse(AuraPulseStart pulse)
    {
        _pulse = pulse;
        _pulseSeconds = 0;
    }

    // The pulse goes up then down, and ends when it is back to 1.
    private float PulseFactor(float speed)
        => Math.Max(_pulse.Factor + (speed - _settings.PulseDeceleration * _pulseSeconds / 2) * _pulseSeconds, 1);

    /// <summary>What the scales win or lose while the aura appears or fades.</summary>
    private float Added(LinearRamp uprightFade)
    {
        if (!_isLit)
            return (Form == AuraForm.Motion ? _settings.MotionFadeScale : uprightFade).At(_seconds);
        return IsAppearing ? _settings.MotionAppearScale.At(_seconds) : 0;
    }
}
