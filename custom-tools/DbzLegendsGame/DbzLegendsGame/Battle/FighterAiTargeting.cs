namespace DbzLegendsGame.Battle;

/// <summary>
/// Chooses the opponent of one fighter driven by the game. The opponents have their rank in their team, from 0. It only
/// proposes: the teams keep the real target.
/// </summary>
public sealed class FighterAiTargeting
{
    private readonly int _rank;
    private readonly float _retaliationSeconds;

    // While it lasts, only another hit or the defeat of the target changes the target.
    private float _holdSeconds;

    /// <param name="rank">The rank of the fighter in its own team: it prefers the opponent of the same rank.</param>
    public FighterAiTargeting(int rank, float retaliationSeconds)
    {
        _rank = rank;
        _retaliationSeconds = retaliationSeconds;
        Target = rank;
    }

    public int Target { get; private set; }

    /// <summary>An opponent hit the fighter, which did not guard. The active fighter of a team keeps its target.</summary>
    public void HitBy(int opponent, bool isActive)
    {
        if (!isActive)
            Aim(opponent);
    }

    /// <summary>Returns the rank of the target.</summary>
    /// <param name="standing">For each opponent, whether it can still fight.</param>
    /// <param name="activeOpponent">The rank of the active fighter of the other team.</param>
    /// <param name="isFree">The fighter neither attacks nor suffers an attack.</param>
    public int Update(ReadOnlySpan<bool> standing, int activeOpponent, bool isActive, bool isFree, float seconds)
    {
        _holdSeconds = isActive ? 0 : _holdSeconds - seconds;
        int wanted = IsStanding(standing, _rank) ? _rank : activeOpponent;
        if (wanted != Target && (!IsStanding(standing, Target) || (isFree && _holdSeconds <= 0)))
            Aim(wanted);
        return Target;
    }

    private void Aim(int opponent)
    {
        Target = opponent;
        _holdSeconds = _retaliationSeconds;
    }

    private static bool IsStanding(ReadOnlySpan<bool> standing, int opponent) => opponent < standing.Length && standing[opponent];
}
