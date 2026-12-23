using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>What the screen of a battle shows. It reads the state of the battle and decides nothing about it.</summary>
public sealed class BattleHudViewModel : ObservableModel
{
    private readonly BattleFlow _battle;
    private readonly BattleHudSettings _settings;
    private readonly float _maximumKi;
    private readonly FighterPanelViewModel?[] _panels = new FighterPanelViewModel?[BattleSeats.Count];

    // The counter of the game starts at 1: the first chain it can show has two hits.
    private int _record;
    private float _recordSecondsLeft;
    private bool _isRecordShown;

    public BattleHudViewModel(BattleFlow battle, BattleRules rules, BattleHudSettings settings, float maximumKi)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumKi);
        _battle = battle;
        _settings = settings;
        _maximumKi = maximumKi;
        _record = settings.MinimumCombo - 1;
        Gauge = new BattleGaugeViewModel(settings);
        for (int seat = 0; seat < BattleSeats.Count; seat++)
        {
            if (battle.Roster.IsPresent(seat))
                _panels[seat] = new FighterPanelViewModel(battle.Roster.CharacterOf(seat), rules.MaximumHealth, settings);
        }

        ShowPanels();
    }

    /// <summary>One panel per seat; null for a seat without a fighter.</summary>
    public IReadOnlyList<FighterPanelViewModel?> Panels => _panels;

    public BattleGaugeViewModel Gauge { get; }

    /// <summary>The longest chain of the battle.</summary>
    public int Record { get => _record; private set => Set(ref _record, value); }

    /// <summary>Whether the banner of the record is on the screen; it takes time to come in and to leave.</summary>
    public bool IsRecordShown { get => _isRecordShown; private set => Set(ref _isRecordShown, value); }

    /// <summary>Takes what happened to a fighter, once.</summary>
    public void Receive(IBattleEvent battleEvent)
    {
        ArgumentNullException.ThrowIfNull(battleEvent);
        switch (battleEvent)
        {
            case AttackStarted attack:
                _panels[attack.Fighter]?.Hold(FighterExpression.Attacking);
                break;
            case AttackEnded attack:
                _panels[attack.Fighter]?.Release(FighterExpression.Attacking);
                break;
            case ReactionStarted reaction:
                _panels[reaction.Fighter]?.Hold(FighterExpression.Hurt);
                break;
            case ReactionEnded reaction:
                _panels[reaction.Fighter]?.Release(FighterExpression.Hurt);
                break;
            case ComboChanged combo:
                _panels[combo.Fighter]?.SetCombo(combo.Combo);
                CompareWithRecord(combo);
                break;
        }
    }

    /// <summary>To call after <see cref="BattleFlow.Update"/>.</summary>
    /// <param name="stateOf">The state of the fighter of a seat (<see cref="IBattleFighters.StateOf"/>).</param>
    public void Update(float seconds, Func<int, FighterSnapshot> stateOf)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        ArgumentNullException.ThrowIfNull(stateOf);
        for (int seat = 0; seat < _panels.Length; seat++)
        {
            if (_panels[seat] is not { } panel)
                continue;
            FighterSnapshot fighter = stateOf(seat);
            panel.Update(seconds, fighter.Health, fighter.Ki / _maximumKi);
        }

        ShowPanels();
        Gauge.Update(seconds, _battle.Balance);

        _recordSecondsLeft -= seconds;
        IsRecordShown = _recordSecondsLeft > 0 && _battle.Phase != BattlePhase.SuperAttack;
    }

    /// <summary>The active fighter is at the top, the others follow in the order of their seats. All leave during a super attack.</summary>
    private void ShowPanels()
    {
        bool isSuperAttack = _battle.Phase == BattlePhase.SuperAttack;
        BattleRoster roster = _battle.Roster;
        Gauge.IsShown = !isSuperAttack;
        int row = 0;
        for (int seat = 0; seat < _panels.Length; seat++)
        {
            if (seat % BattleSeats.TeamSize == 0)
                row = 1;
            if (_panels[seat] is not { } panel)
                continue;

            bool isStanding = roster.IsStanding(seat);
            panel.IsShown = isStanding && !isSuperAttack;
            if (isSuperAttack)
                panel.ShowsCombo = false;
            if (!isStanding)
                continue;

            panel.IsActive = roster.ActiveOf(BattleRoster.SideOf(seat)) == seat;
            panel.Row = panel.IsActive ? 0 : row++;
            panel.TargetPortrait = _panels[roster.TargetOf(seat)]!.Portrait;
        }
    }

    private void CompareWithRecord(ComboChanged combo)
    {
        if (combo.Combo <= _record || !Counts(BattleRoster.SideOf(combo.Fighter)))
            return;
        Record = Math.Min(combo.Combo, _settings.MaximumCombo);
        _recordSecondsLeft = _settings.RecordMoveSeconds + _settings.RecordHoldSeconds;
        IsRecordShown = true;
    }

    /// <summary>The records of the players count, or all of them when the AI plays alone.</summary>
    private bool Counts(BattleSide side)
    {
        BattleConfiguration configuration = _battle.Roster.Configuration;
        return configuration.TeamOf(side).Controller != BattleController.Ai
               || configuration.TeamOf(BattleRoster.Opposite(side)).Controller == BattleController.Ai;
    }
}
