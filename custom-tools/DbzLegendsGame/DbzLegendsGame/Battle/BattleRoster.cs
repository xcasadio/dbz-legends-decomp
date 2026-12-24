using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>Who is in the battle: the active fighter of each team, the target of each fighter, and the defeated ones.</summary>
public sealed class BattleRoster
{
    private const int NoCharacter = 0;

    private readonly int[] _characters = new int[BattleSeats.Count];
    private readonly int[] _targets = new int[BattleSeats.Count];
    private readonly bool[] _defeated = new bool[BattleSeats.Count];
    private readonly int[] _active = new int[2];

    public BattleRoster(BattleConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        Configuration = configuration;
        foreach (BattleSide side in Enum.GetValues<BattleSide>())
        {
            IReadOnlyList<int> fighters = configuration.TeamOf(side).Fighters;
            for (int place = 0; place < fighters.Count; place++)
                _characters[FirstSeat(side) + place] = fighters[place];
            _active[(int)side] = FirstSeat(side);
        }

        for (int seat = 0; seat < BattleSeats.Count; seat++)
            _targets[seat] = TargetInFront(seat);
    }

    public BattleConfiguration Configuration { get; }

    public static BattleSide SideOf(int seat) => (BattleSide)BattleSeats.TeamOf(seat);

    public static BattleSide Opposite(BattleSide side) => side == BattleSide.Team1 ? BattleSide.Team2 : BattleSide.Team1;

    /// <summary>Whether the battle started with a fighter in this seat.</summary>
    public bool IsPresent(int seat) => _characters[seat] != NoCharacter;

    /// <summary>Whether the seat has a fighter that is not defeated.</summary>
    public bool IsStanding(int seat) => IsPresent(seat) && !_defeated[seat];

    /// <summary>The number of the character of a seat, from 1.</summary>
    public int CharacterOf(int seat)
        => IsPresent(seat) ? _characters[seat] : throw new ArgumentException($"There is no fighter in the seat {seat}.", nameof(seat));

    public int StandingCount(BattleSide side)
    {
        int count = 0;
        for (int place = 0; place < BattleSeats.TeamSize; place++)
        {
            if (IsStanding(FirstSeat(side) + place))
                count++;
        }

        return count;
    }

    /// <summary>The seat of the fighter its player directs. Once the team is defeated, the last one it was.</summary>
    public int ActiveOf(BattleSide side) => _active[(int)side];

    /// <summary>The seat of the opponent a fighter faces.</summary>
    public int TargetOf(int seat) => _targets[seat];

    /// <summary>The next standing fighter of the team becomes the active one.</summary>
    /// <param name="step">1 for the next one, -1 for the previous one.</param>
    /// <returns>Whether it changed.</returns>
    public bool ChangeActive(BattleSide side, int step)
    {
        int next = Neighbour(ActiveOf(side), step);
        if (next == ActiveOf(side))
            return false;
        _active[(int)side] = next;
        AimAgain(Opposite(side));
        return true;
    }

    /// <summary>The active fighter of the team faces the next standing opponent.</summary>
    /// <param name="step">1 for the next one, -1 for the previous one.</param>
    /// <returns>Whether it changed.</returns>
    public bool ChangeTarget(BattleSide side, int step)
    {
        int active = ActiveOf(side);
        int next = Neighbour(_targets[active], step);
        if (next == _targets[active])
            return false;
        _targets[active] = next;
        return true;
    }

    /// <summary>A fighter faces this opponent, as the AI wants.</summary>
    /// <exception cref="ArgumentException">The target is not a standing opponent.</exception>
    public void Aim(int seat, int target)
    {
        if (SideOf(seat) == SideOf(target) || !IsStanding(target))
            throw new ArgumentException($"The fighter {seat} cannot face the fighter {target}.", nameof(target));
        _targets[seat] = target;
    }

    /// <summary>Takes fighters out of the battle, all at the same time, and replaces the active ones among them.</summary>
    public void Defeat(IReadOnlyCollection<int> seats)
    {
        ArgumentNullException.ThrowIfNull(seats);
        foreach (int seat in seats)
            _defeated[seat] = true;

        foreach (BattleSide side in Enum.GetValues<BattleSide>())
        {
            if (!IsStanding(ActiveOf(side)) && StandingCount(side) > 0)
                _active[(int)side] = Neighbour(FirstSeat(side) + BattleSeats.TeamSize - 1, 1);
        }

        foreach (BattleSide side in Enum.GetValues<BattleSide>())
            AimAgain(side);
    }

    private static int FirstSeat(BattleSide side) => (int)side * BattleSeats.TeamSize;

    /// <summary>The next standing fighter of the same team, in a loop; the same seat if there is no other.</summary>
    private int Neighbour(int seat, int step)
    {
        if (step is not (1 or -1))
            throw new ArgumentOutOfRangeException(nameof(step));
        int first = FirstSeat(SideOf(seat));
        for (int i = 1; i < BattleSeats.TeamSize; i++)
        {
            int next = first + (seat - first + step * i + BattleSeats.TeamSize * i) % BattleSeats.TeamSize;
            if (IsStanding(next))
                return next;
        }

        return seat;
    }

    /// <summary>The opponent of the same place, or else the active one.</summary>
    private int TargetInFront(int seat)
    {
        int front = (seat + BattleSeats.TeamSize) % BattleSeats.Count;
        return IsStanding(front) ? front : ActiveOf(Opposite(SideOf(seat)));
    }

    /// <summary>After a change in the other team. Against a player, the fighters of the AI always face the one in front of them.</summary>
    private void AimAgain(BattleSide side)
    {
        bool isAiAgainstPlayer = Configuration.TeamOf(side).Controller == BattleController.Ai
                                 && Configuration.TeamOf(Opposite(side)).Controller != BattleController.Ai;
        for (int place = 0; place < BattleSeats.TeamSize; place++)
        {
            int seat = FirstSeat(side) + place;
            if (isAiAgainstPlayer)
                _targets[seat] = TargetInFront(seat);
            else if (!IsStanding(_targets[seat]))
                _targets[seat] = ActiveOf(Opposite(side));
        }
    }
}
