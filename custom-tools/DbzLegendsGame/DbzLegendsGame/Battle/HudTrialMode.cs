using CasaEngine.Core.Time;
using CasaEngine.Framework.Gameplay;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Battle.Hud;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// Shows the display of a battle without fighters: three against three, with a battle written in advance that uses every part of
/// the display. The rules are the real ones; only the events and the values of the fighters are made up.
/// </summary>
public sealed class HudTrialMode : GameplayMode, IBattleHudSource
{
    private const float FullKi = 16000;

    private readonly float[] _health = new float[BattleSeats.Count], _ki = new float[BattleSeats.Count];
    private BattleFlow _battle = null!;
    private float _time;
    private int _next;

    public BattleHudViewModel Hud { get; private set; } = null!;

    /// <summary>What happens, in the order of the seconds since the start of the fight. The seats 0 to 2 are team 1.</summary>
    private static readonly (float Time, Action<HudTrialMode> Do)[] Script =
    [
        (1.0f, trial => trial.Hit(0, 3, combo: 1, damage: 100, gauge: 1500)),
        (1.3f, trial => trial.Hit(0, 3, combo: 2, damage: 100, gauge: 1500)),
        (2.5f, trial => trial.Hit(0, 3, combo: 3, damage: 100, gauge: 1500)),
        (3.0f, trial => trial.Hit(0, 3, combo: 12, damage: 300, gauge: 4000)),
        (4.5f, trial => trial.EndCombo(0, 3)),
        (6.0f, trial => trial._battle.ChangeActive(BattleSide.Team1, 1)),
        (7.0f, trial => trial._battle.ChangeActive(BattleSide.Team2, -1)),
        (8.0f, trial => trial.Hit(5, 1, combo: 1, damage: 500, gauge: 20000)),
        (8.5f, trial => trial.EndCombo(5, 1)),
        (10.0f, trial => trial.Hit(1, 5, combo: 1, damage: 200, gauge: 45000)),
        (10.2f, trial => trial.EndCombo(1, 5)),
        (12.0f, trial => trial.Send(new SuperAttackFinished(trial._time))),
        (14.0f, trial => trial.Fall(5)),
    ];

    public override void Start()
    {
        var assets = Context.World.Game.AssetContentManager;
        Begin(BattleData.Load<BattleRules>(assets, BattleData.RulesName), BattleData.Load<BattleHudSettings>(assets, BattleData.HudSettingsName));
    }

    internal BattleHudViewModel Begin(BattleRules rules, BattleHudSettings settings)
    {
        var configuration = BattleConfiguration.Create(new BattleTeam(BattleController.Player1, [1, 2, 3]),
            new BattleTeam(BattleController.Player2, [4, 5, 6]), arena: 4, BattleDifficulty.Normal);
        _battle = new BattleFlow(configuration, rules);
        Array.Fill(_health, rules.MaximumHealth);
        Array.Fill(_ki, FullKi);
        var hud = new BattleHudViewModel(_battle, rules, settings, FullKi);
        _battle.Start();
        _battle.Update(rules.EnteringSeconds, 0);
        return Hud = hud;
    }

    public override void Update(FrameTime frameTime) => Advance(frameTime.DeltaTime);

    internal void Advance(float seconds)
    {
        _time += seconds;
        for (; _next < Script.Length && Script[_next].Time <= _time; _next++)
            Script[_next].Do(this);

        // The ki goes down and up, each fighter at its own pace.
        for (int seat = 0; seat < _ki.Length; seat++)
            _ki[seat] = FullKi * (0.65f + 0.35f * MathF.Cos(_time * (0.4f + 0.1f * seat)));

        _battle.Update(seconds, _time);
        Hud.Update(seconds, seat => new FighterSnapshot
        {
            Seat = seat, Position = Vector3.Zero, Status = default, Health = _health[seat], Ki = _ki[seat], Target = _battle.Roster.TargetOf(seat),
        });
    }

    private void Hit(int attacker, int target, int combo, float damage, float gauge)
    {
        _health[target] = Math.Max(_health[target] - damage, 0);
        Send(new AttackStarted(_time, attacker, default, false));
        Send(new ReactionStarted(_time, target, FighterReaction.Stagger));
        Send(new ComboChanged(_time, attacker, combo));
        Send(new GaugeContributed(_time, attacker, gauge));
    }

    private void EndCombo(int attacker, int target)
    {
        Send(new AttackEnded(_time, attacker, default, false));
        Send(new ReactionEnded(_time, target, FighterReaction.Stagger));
        Send(new ComboChanged(_time, attacker, 0));
    }

    private void Fall(int seat)
    {
        _health[seat] = 0;
        Send(new ReactionStarted(_time, seat, FighterReaction.KnockedOut));
        Send(new FighterKnockedOut(_time, seat));
    }

    private void Send(IBattleEvent battleEvent)
    {
        _battle.Receive(battleEvent);
        Hud.Receive(battleEvent);
    }
}
