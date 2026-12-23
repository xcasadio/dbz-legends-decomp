using System.Numerics;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>Which of the last things that happened were of a kind.</summary>
public sealed class RepetitionMemory
{
    private readonly uint _mask;
    private uint _last;

    /// <param name="length">How many things are remembered, 32 at most.</param>
    public RepetitionMemory(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, 32);
        _mask = uint.MaxValue >> (32 - length);
    }

    public int Count => BitOperations.PopCount(_last);

    public void Add(bool isOfTheKind) => _last = ((_last << 1) | (isOfTheKind ? 1u : 0u)) & _mask;

    public void Clear() => _last = 0;
}

/// <summary>What a fighter driven by the game remembers, to notice an opponent who always does the same.</summary>
public sealed class FighterAiMemory(int length)
{
    private int? _selfChanges, _targetChanges;
    private int _targetId;
    private FighterAction? _lastLaunch, _launchBefore;

    /// <summary>Among the last things the fighter did or suffered, the shots that hit it.</summary>
    public RepetitionMemory ShotsTaken { get; } = new(length);

    /// <summary>Among the last actions of the target, without its moves: its strikes, and its launches.</summary>
    public RepetitionMemory TargetStrikes { get; } = new(length);
    public RepetitionMemory TargetLaunches { get; } = new(length);

    /// <summary>Looks at the fighters. A new target is not known yet.</summary>
    public void Update(in FighterAiSituation situation)
    {
        if (_targetId != situation.TargetId)
        {
            _targetId = situation.TargetId;
            _targetChanges = null;
            _lastLaunch = _launchBefore = null;
            TargetStrikes.Clear();
            TargetLaunches.Clear();
        }

        if (_selfChanges != situation.Self.Changes)
        {
            _selfChanges = situation.Self.Changes;
            ShotsTaken.Add(situation.Self.Condition == FighterCondition.HitByShot);
        }

        FighterStatus target = situation.Target;
        if (_targetChanges == target.Changes)
            return;
        _targetChanges = target.Changes;
        bool isAble = target.Condition == FighterCondition.Able;
        if (isAble && target.Action is FighterAction.Stay or FighterAction.Forward or FighterAction.Back or FighterAction.Chase)
            return;
        TargetStrikes.Add(isAble && target.Action == FighterAction.Strike);
        TargetLaunches.Add(target.IsLaunching);
    }

    /// <summary>Remembers a launch of the target that reached the fighter; returns whether it is one of the two before.</summary>
    public bool Recognizes(FighterAction launch)
    {
        bool isKnown = launch == _lastLaunch || launch == _launchBefore;
        (_lastLaunch, _launchBefore) = (launch, _lastLaunch);
        return isKnown;
    }
}
