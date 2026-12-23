using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Menus;

/// <summary>
/// The rules of the choice of the two teams (RunVsTeamSelect, SELECT.EXE @ 0x80031E98; docs/VS_SELECT_STUDY.md, 2): six
/// places, a cursor for each team, and the confirmation of each team. It draws nothing. The result does not depend on how the
/// time is cut.
/// </summary>
public sealed class TeamSelection
{
    /// <summary>The number of an empty place.</summary>
    public const int Empty = 0;

    /// <summary>The column after the places, where a team is confirmed.</summary>
    public const int ConfirmColumn = BattleConfiguration.MaximumTeamSize;

    private const int TeamCount = 2;
    private const int DirectionCount = 4;

    private readonly VsMode _mode;
    private readonly IReadOnlyList<int> _fighters;
    private readonly HeldRepeat _repeat;
    private readonly int[] _places;
    private readonly int[] _cursors = new int[TeamCount];
    private readonly bool[] _confirmed = new bool[TeamCount];

    // For each direction of each player, the time before its next repeat; null when it is not held. Player 1 comes first, so
    // two steps at the same time always have the same order.
    private readonly double?[] _nextRepeats = new double?[TeamCount * DirectionCount];

    /// <param name="fighters">The numbers of the fighters to choose from, in the order of the list.</param>
    /// <param name="places">The places of the last visit, one team after the other; null when all are empty.</param>
    /// <exception cref="ArgumentException">A place holds a fighter that is not in the list, or that another place has.</exception>
    public TeamSelection(VsMode mode, IReadOnlyList<int> fighters, HeldRepeat repeat, IReadOnlyList<int>? places = null)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        if (repeat.Delay <= 0 || repeat.Interval <= 0)
            throw new ArgumentException($"A direction cannot repeat with {repeat}.", nameof(repeat));
        // With fewer fighters than places, a place could find no free fighter.
        if (fighters.Count < VsBattle.PlaceCount || fighters.Contains(Empty) || fighters.Distinct().Count() != fighters.Count)
            throw new ArgumentException($"The list needs at least {VsBattle.PlaceCount} fighters, all different.", nameof(fighters));

        _mode = mode;
        _fighters = fighters;
        _repeat = repeat;
        _places = places?.ToArray() ?? new int[VsBattle.PlaceCount];
        if (_places.Length != VsBattle.PlaceCount)
            throw new ArgumentException($"There are {_places.Length} places instead of {VsBattle.PlaceCount}.", nameof(places));

        int[] chosen = _places.Where(fighter => fighter != Empty).ToArray();
        if (chosen.Distinct().Count() != chosen.Length || chosen.Except(fighters).Any())
            throw new ArgumentException($"The places {string.Join(" ", _places)} hold a fighter twice, or one that is not in the list.", nameof(places));
    }

    public TeamSelectionState State { get; private set; }

    /// <summary>The number of the fighter of each place, one team after the other; <see cref="Empty"/> for an empty one.</summary>
    public IReadOnlyList<int> Places => _places;

    /// <summary>The column of the cursor of a team: a place from 0, or <see cref="ConfirmColumn"/>.</summary>
    public int CursorOf(BattleSide team) => _cursors[(int)team];

    public bool IsConfirmed(BattleSide team) => _confirmed[(int)team];

    /// <summary>A player directs this team now.</summary>
    public bool IsActive(BattleSide team)
        => State == TeamSelectionState.Choosing && !IsConfirmed(team)
            && (_mode == VsMode.PlayerVsPlayer || team == BattleSide.Team1 || IsConfirmed(BattleSide.Team1));

    /// <summary>Plays the orders of both players. Once the choice is over, nothing changes any more.</summary>
    /// <param name="seconds">The time since the last update.</param>
    public void Update(TeamSelectionInput player1, TeamSelectionInput player2, double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        // Player 2 directs nothing against the AI.
        if (_mode != VsMode.PlayerVsPlayer)
            player2 = default;

        ReadOnlySpan<bool> held =
        [
            player1.Left, player1.Right, player1.Down, player1.Up,
            player2.Left, player2.Right, player2.Down, player2.Up,
        ];

        // What was held at the last update stayed held until this one: a release is only seen now. Repeats therefore come before
        // releases, or the last ones of a hold would depend on the frame rate.
        PlayRepeats(seconds);
        Release(held);
        for (int player = 0; player < TeamCount; player++)
        {
            Press(player, held);
            TeamSelectionInput input = player == 0 ? player1 : player2;
            if (input.Confirm)
                Confirm(player);
            if (input.Cancel)
                Cancel(player);
        }
    }

    private void Release(ReadOnlySpan<bool> held)
    {
        for (int order = 0; order < held.Length; order++)
        {
            if (!held[order])
                _nextRepeats[order] = null;
        }
    }

    // In the order of time, whoever asks: a long update gives the same fighters as several short ones.
    private void PlayRepeats(double seconds)
    {
        while (true)
        {
            int next = -1;
            for (int order = 0; order < _nextRepeats.Length; order++)
            {
                if (_nextRepeats[order] is { } time && time <= seconds && (next < 0 || time < _nextRepeats[next]))
                    next = order;
            }

            if (next < 0)
                break;

            Move(next);
            _nextRepeats[next] += _repeat.Interval;
        }

        for (int order = 0; order < _nextRepeats.Length; order++)
            _nextRepeats[order] -= seconds;
    }

    private void Press(int player, ReadOnlySpan<bool> held)
    {
        for (int order = player * DirectionCount; order < (player + 1) * DirectionCount; order++)
        {
            if (!held[order] || _nextRepeats[order] is not null)
                continue;

            _nextRepeats[order] = _repeat.Delay;
            Move(order);
        }
    }

    private void Move(int order)
    {
        if (TeamDirectedBy(order / DirectionCount) is not { } team)
            return;

        ref int cursor = ref _cursors[team];
        switch (order % DirectionCount)
        {
            case 0:
                cursor = Math.Max(cursor - 1, 0);
                break;
            case 1:
                cursor = Math.Min(cursor + 1, ConfirmColumn);
                break;
            case 2:
                ChangeFighter(team, cursor, 1);
                break;
            case 3:
                ChangeFighter(team, cursor, -1);
                break;
        }
    }

    // The empty place is an entry of the loop, before the first fighter.
    private void ChangeFighter(int team, int column, int step)
    {
        if (column == ConfirmColumn)
            return;

        ref int place = ref _places[team * BattleConfiguration.MaximumTeamSize + column];
        int entryCount = _fighters.Count + 1;
        int entry = place == Empty ? 0 : IndexOf(place) + 1;
        int candidate;
        do
        {
            entry = (entry + step + entryCount) % entryCount;
            candidate = entry == 0 ? Empty : _fighters[entry - 1];
        }
        while (candidate != Empty && Array.IndexOf(_places, candidate) >= 0);

        place = candidate;
    }

    private int IndexOf(int fighter)
    {
        for (int i = 0; i < _fighters.Count; i++)
        {
            if (_fighters[i] == fighter)
                return i;
        }

        throw new InvalidOperationException($"The fighter {fighter} is not in the list.");
    }

    private void Confirm(int player)
    {
        if (TeamDirectedBy(player) is not { } team || _cursors[team] != ConfirmColumn
            || _places.AsSpan(team * BattleConfiguration.MaximumTeamSize, BattleConfiguration.MaximumTeamSize).IndexOfAnyExcept(Empty) < 0)
            return;

        _confirmed[team] = true;
        // Against the AI, player 1 now chooses the second team, from its first place.
        if (_mode != VsMode.PlayerVsPlayer && team == 0)
            _cursors[1] = 0;
        if (_confirmed[0] && _confirmed[1])
            State = TeamSelectionState.Confirmed;
    }

    private void Cancel(int player)
    {
        if (State != TeamSelectionState.Choosing || (_mode != VsMode.PlayerVsPlayer && player != 0))
            return;

        if (!_confirmed[0] && !_confirmed[1])
            State = TeamSelectionState.Cancelled;
        else
            _confirmed[_mode == VsMode.PlayerVsPlayer ? player : 0] = false;
    }

    private int? TeamDirectedBy(int player)
    {
        int team = _mode == VsMode.PlayerVsPlayer ? player : _confirmed[0] ? 1 : 0;
        bool isAllowed = _mode == VsMode.PlayerVsPlayer || player == 0;
        return isAllowed && IsActive((BattleSide)team) ? team : null;
    }
}
