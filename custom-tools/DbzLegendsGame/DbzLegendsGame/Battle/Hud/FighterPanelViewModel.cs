using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>The panel of one fighter. The screen moves, enlarges and turns it over when these values change.</summary>
public sealed class FighterPanelViewModel : ObservableModel
{
    private readonly BattleHudSettings _settings;
    private readonly float _maximumHealth;
    private readonly int _character;

    private FighterExpression _expression;
    private float _faceSecondsLeft;
    private bool _isFaceHeld;
    private float _shownHealth;

    private bool _isShown, _isActive, _showsCombo;
    private int _row, _combo;
    private string _portrait, _targetPortrait = "";
    private float _health = 1, _ki = 1;

    internal FighterPanelViewModel(int character, float maximumHealth, BattleHudSettings settings)
    {
        _character = character;
        _maximumHealth = maximumHealth;
        _settings = settings;
        _shownHealth = maximumHealth;
        _portrait = FighterPortraits.SpriteName(character, FighterExpression.Normal);
    }

    /// <summary>Whether the panel is on the screen; otherwise it is out of it, on its side.</summary>
    public bool IsShown { get => _isShown; internal set => Set(ref _isShown, value); }

    /// <summary>The row of the panel, 0 at the top. It stays the same while the panel leaves.</summary>
    public int Row { get => _row; internal set => Set(ref _row, value); }

    /// <summary>The panel of the active fighter is larger and shows its target.</summary>
    public bool IsActive { get => _isActive; internal set => Set(ref _isActive, value); }

    /// <summary>The name of the sprite of the head.</summary>
    public string Portrait { get => _portrait; private set => Set(ref _portrait, value); }

    /// <summary>The name of the sprite of the head of the target.</summary>
    public string TargetPortrait { get => _targetPortrait; internal set => Set(ref _targetPortrait, value); }

    /// <summary>The part of the bar of the health, from 0 to 1. It is late on the real health.</summary>
    public float Health { get => _health; private set => Set(ref _health, value); }

    /// <summary>The part of the bar of the ki, from 0 to 1.</summary>
    public float Ki { get => _ki; private set => Set(ref _ki, value); }

    /// <summary>The panel shows the length of the chain in the place of the bars.</summary>
    public bool ShowsCombo { get => _showsCombo; internal set => Set(ref _showsCombo, value); }

    /// <summary>The length of the last chain shown. It stays while the panel turns back to the bars.</summary>
    public int Combo { get => _combo; private set => Set(ref _combo, value); }

    /// <summary>Shows a face until <see cref="Release"/>.</summary>
    internal void Hold(FighterExpression expression)
    {
        _isFaceHeld = true;
        _expression = expression;
        Portrait = FighterPortraits.SpriteName(_character, expression);
    }

    /// <summary>The action of a face ended: it stays a little longer. The end of an action whose face is gone changes nothing.</summary>
    internal void Release(FighterExpression expression)
    {
        if (!_isFaceHeld || _expression != expression)
            return;
        _isFaceHeld = false;
        _faceSecondsLeft = _settings.FaceSeconds;
    }

    internal void SetCombo(int combo)
    {
        ShowsCombo = combo >= _settings.MinimumCombo;
        if (ShowsCombo)
            Combo = Math.Min(combo, _settings.MaximumCombo);
    }

    internal void Update(float seconds, float health, float kiPart)
    {
        _shownHealth = Follow(_shownHealth, health, seconds);
        Health = _shownHealth / _maximumHealth;
        Ki = kiPart;

        if (_isFaceHeld || _expression == FighterExpression.Normal)
            return;
        _faceSecondsLeft -= seconds;
        if (_faceSecondsLeft > 0)
            return;
        _expression = FighterExpression.Normal;
        Portrait = FighterPortraits.SpriteName(_character, FighterExpression.Normal);
    }

    /// <summary>Fast while it is far, then slowly. An empty bar does not wait.</summary>
    private float Follow(float shown, float health, float seconds)
    {
        if (health <= 0 || health >= shown)
            return health;

        float slowFrom = health + _settings.HealthFastGap;
        if (shown > slowFrom)
        {
            float fastSeconds = Math.Min((shown - slowFrom) / _settings.HealthFastPerSecond, seconds);
            shown -= fastSeconds * _settings.HealthFastPerSecond;
            seconds -= fastSeconds;
        }

        return Math.Max(shown - seconds * _settings.HealthSlowPerSecond, health);
    }
}
