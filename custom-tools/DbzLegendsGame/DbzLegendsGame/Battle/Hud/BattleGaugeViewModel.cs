namespace DbzLegendsGame.Battle.Hud;

/// <summary>The gauge of POWER BALANCE. The colour of each team scrolls toward the other one, faster while its team gains.</summary>
public sealed class BattleGaugeViewModel : ObservableModel
{
    private readonly BattleHudSettings _settings;
    private float _followed, _team1Speed, _team2Speed;

    private bool _isShown = true, _isFull;
    private float _team1Part = 0.5f, _team1Scroll, _team2Scroll;

    internal BattleGaugeViewModel(BattleHudSettings settings)
    {
        _settings = settings;
        _team1Speed = _team2Speed = settings.GaugeScrollMinimum;
    }

    public bool IsShown { get => _isShown; internal set => Set(ref _isShown, value); }

    /// <summary>The gauge blinks.</summary>
    public bool IsFull { get => _isFull; private set => Set(ref _isFull, value); }

    /// <summary>The part of the bar in the colour of team 1, from 0 to 1.</summary>
    public float Team1Part { get => _team1Part; private set => Set(ref _team1Part, value); }

    /// <summary>How far each colour went toward the other one, in pixels, less than the length it repeats after.</summary>
    public float Team1Scroll { get => _team1Scroll; private set => Set(ref _team1Scroll, value); }

    /// <inheritdoc cref="Team1Scroll"/>
    public float Team2Scroll { get => _team2Scroll; private set => Set(ref _team2Scroll, value); }

    internal void Update(float seconds, PowerBalance balance)
    {
        Team1Part = balance.Team1Part;
        IsFull = balance.Winner is not null;

        float gain = balance.Value - _followed;
        float gainSeconds = Math.Min(Math.Abs(gain) / _settings.GaugeFollowPerSecond, seconds);
        Scroll(gainSeconds, Math.Sign(gain));
        Scroll(seconds - gainSeconds, 0);
        _followed = gainSeconds < seconds ? balance.Value : _followed + Math.Sign(gain) * gainSeconds * _settings.GaugeFollowPerSecond;
    }

    private void Scroll(float seconds, int gain)
    {
        Team1Scroll = (_team1Scroll + Advance(ref _team1Speed, gain > 0, seconds)) % _settings.GaugeScrollLength;
        Team2Scroll = (_team2Scroll + Advance(ref _team2Speed, gain < 0, seconds)) % _settings.GaugeScrollLength;
    }

    /// <summary>The way made at a constant acceleration up to a limit speed.</summary>
    private float Advance(ref float speed, bool gains, float seconds)
    {
        float limit = gains ? _settings.GaugeScrollMaximum : _settings.GaugeScrollMinimum;
        float changeSeconds = Math.Min(Math.Abs(limit - speed) / _settings.GaugeScrollAcceleration, seconds);
        float end = changeSeconds < seconds ? limit : speed + Math.Sign(limit - speed) * changeSeconds * _settings.GaugeScrollAcceleration;
        float way = (speed + end) / 2 * changeSeconds + limit * (seconds - changeSeconds);
        speed = end;
        return way;
    }
}
