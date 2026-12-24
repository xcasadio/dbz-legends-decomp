using MGUI.Core.UI;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>Draws POWER BALANCE: the colours of team 1 cover those of team 2 up to the limit, and each colour goes toward the
/// other one.</summary>
internal sealed class BattleGaugeView
{
    private const float Period = BattleHudLayout.GaugeBarWidth;

    private readonly BattleGaugeViewModel _model;
    private readonly MGElement _gauge, _team1;
    private readonly MGElement[] _colors1, _colors2, _full;
    private float _hiddenDistance, _blinkSeconds;

    public BattleGaugeView(Func<string, MGElement> find, BattleGaugeViewModel model)
    {
        _model = model;
        _gauge = find(BattleHudElements.Gauge);
        _team1 = find(BattleHudElements.GaugeTeam1);
        _colors1 = [find(BattleHudElements.Colors(1, 0)), find(BattleHudElements.Colors(1, 1))];
        _colors2 = [find(BattleHudElements.Colors(2, 0)), find(BattleHudElements.Colors(2, 1))];
        _full = [find(BattleHudElements.FullGauge(1)), find(BattleHudElements.FullGauge(2))];
        _hiddenDistance = model.IsShown ? 0 : BattleHudLayout.GaugeHiddenDistance;
        Update(0);
    }

    public void Update(float seconds)
    {
        float way = seconds * BattleHudLayout.GaugePixelsPerSecond;
        _hiddenDistance = MathHelper.Clamp(_hiddenDistance + (_model.IsShown ? -way : way), 0, BattleHudLayout.GaugeHiddenDistance);
        _gauge.RenderTransform.Translation = new Vector2(0, _hiddenDistance);

        float limit = Period * _model.Team1Part;
        _team1.RenderTransform.Translation = new Vector2(limit - Period, 0);
        for (int copy = 0; copy < 2; copy++)
        {
            // The colours stay in their place in the bar whatever the limit is.
            _colors1[copy].RenderTransform.Translation = new Vector2(Period - limit + _model.Team1Scroll - Period * copy, 0);
            _colors2[copy].RenderTransform.Translation = new Vector2(Period * copy - _model.Team2Scroll, 0);
        }

        _blinkSeconds = _model.IsFull ? (_blinkSeconds + seconds) % (2 * BattleHudLayout.BlinkSeconds) : 0;
        bool isBright = _model.IsFull && _blinkSeconds < BattleHudLayout.BlinkSeconds;
        _full[0].Show(isBright && _model.Team1Part > 0.5f);
        _full[1].Show(isBright && _model.Team1Part <= 0.5f);
    }
}
