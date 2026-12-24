using DbzLegendsGame.Battle.Contracts;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>Draws the panel of one fighter: it goes to its place, grows, and turns over to show the length of a chain.</summary>
internal sealed class BattlePanelView
{
    private readonly FighterPanelViewModel _model;
    private readonly bool _isMirrored;
    private readonly MGElement _panel, _body, _health, _ki, _connect;
    private readonly MGImage _portrait, _target;
    private Number _number, _oldNumber;

    private Vector2 _from, _to;
    private float _move = 1, _growth, _turn, _output, _change = 1;

    /// <summary>A number of one or two digits, on a layer.</summary>
    private sealed class Number(Func<string, MGElement> find, string name)
    {
        private readonly MGImage _tens = (MGImage)find(name + BattleHudElements.Tens);
        private readonly MGImage _units = (MGImage)find(name + BattleHudElements.Units);

        public MGElement Layer { get; } = find(name);

        public int Value { get; private set; }

        public int Digits => Value >= 10 ? 2 : 1;

        public void Set(int value)
        {
            Value = value;
            HudDrawing.Show(_tens, _units, value);
            _units.RenderTransform.Translation = new Vector2(value >= 10 ? BattleHudLayout.DigitDistance : 0, 0);
        }
    }

    public BattlePanelView(Func<string, MGElement> find, int seat, FighterPanelViewModel model)
    {
        _model = model;
        _isMirrored = BattleRoster.SideOf(seat) == BattleSide.Team2;
        string name = BattleHudElements.Panel(seat);
        _panel = find(name);
        _body = find(name + BattleHudElements.Body);
        _health = find(name + BattleHudElements.Health);
        _ki = find(name + BattleHudElements.Ki);
        _connect = find(name + BattleHudElements.Connect);
        _portrait = (MGImage)find(name + BattleHudElements.Portrait);
        _target = (MGImage)find(name + BattleHudElements.Target);
        _number = new Number(find, name + BattleHudElements.FirstNumber);
        _oldNumber = new Number(find, name + BattleHudElements.SecondNumber);

        // A panel comes in from its side when the display opens.
        _from = _to = BattleHudLayout.HiddenPanel;
        _growth = model.IsActive ? 1 : 0;
        Update(0);
    }

    public void Update(float seconds)
    {
        Move(seconds);
        _growth = BattleHudLayout.Advance(_growth, _model.IsActive, seconds, BattleHudLayout.GrowSeconds);
        Turn(seconds);
        Draw();
    }

    private void Move(float seconds)
    {
        Vector2 place = BattleHudLayout.PanelPoint(_model.IsShown, _model.Row);
        if (place != _to)
        {
            _from = Vector2.Lerp(_from, _to, _move);
            _to = place;
            _move = 0;
        }

        _move = BattleHudLayout.Advance(_move, true, seconds, BattleHudLayout.MoveSeconds);
    }

    /// <summary>The panel turns over, then the number comes out. It goes back the other way.</summary>
    private void Turn(float seconds)
    {
        _change = BattleHudLayout.Advance(_change, true, seconds, BattleHudLayout.NumberChangeSeconds);
        if (!_model.ShowsCombo)
        {
            if (_output > 0)
                _output = BattleHudLayout.Advance(_output, false, seconds, BattleHudLayout.NumberOutSeconds);
            else
                _turn = BattleHudLayout.Advance(_turn, false, seconds, BattleHudLayout.TurnSeconds);
            return;
        }

        if (_turn < 1)
        {
            _turn = BattleHudLayout.Advance(_turn, true, seconds, BattleHudLayout.TurnSeconds);
            _number.Set(_model.Combo);
            return;
        }

        _output = BattleHudLayout.Advance(_output, true, seconds, BattleHudLayout.NumberOutSeconds);
        if (_output < 1 || _change < 1 || _number.Value == _model.Combo)
            return;
        (_number, _oldNumber) = (_oldNumber, _number);
        _number.Set(_model.Combo);
        _change = 0;
    }

    private void Draw()
    {
        BattleHudLayout.PanelParts parts = BattleHudLayout.PanelParts.At(_growth);
        float height = BattleHudLayout.TurnHeight(_turn);
        bool isBack = _turn >= 0.5f;

        Vector2 place = Vector2.Lerp(_from, _to, _move);
        _panel.RenderTransform.Translation = _isMirrored ? new Vector2(BattleHudLayout.SideWidth - place.X, place.Y) : place;

        _body.Place(Side(parts.Panel with { Y = parts.Panel.Y * height, Height = parts.Panel.Height * height }), _isMirrored);
        _portrait.SourceName = _model.Portrait;
        _portrait.Place(Side(parts.Portrait), _isMirrored);

        _health.Show(!isBack);
        _health.Place(Side(Filled(BattleHudLayout.OnPanel(parts.Health, parts.Panel, height), _model.Health)));
        _ki.Place(Side(Filled(BattleHudLayout.OnPanel(parts.Ki, parts.Panel, height), _model.Ki)));
        _connect.Show(isBack);
        _connect.Place(Side(BattleHudLayout.OnPanel(parts.Connect, parts.Panel, height)));

        // A target looks at the panel.
        _target.Show(!isBack && _model.TargetPortrait.Length > 0);
        if (_model.TargetPortrait.Length > 0)
            _target.SourceName = _model.TargetPortrait;
        _target.Place(Side(BattleHudLayout.TargetPlace(parts, height)), !_isMirrored);

        DrawNumbers(parts);
    }

    private void DrawNumbers(BattleHudLayout.PanelParts parts)
    {
        _number.Layer.Show(_output > 0);
        _oldNumber.Layer.Show(_output > 0 && _change < 1);
        if (_output <= 0)
            return;

        HudPlace number = Side(BattleHudLayout.NumberPlace(parts, _number.Digits, _output));
        if (_change < 1)
        {
            HudPlace old = Side(BattleHudLayout.NumberPlace(parts, _oldNumber.Digits, _output));
            (old, number) = BattleHudLayout.NumberChange(old, number, _change);
            _oldNumber.Layer.Place(old with { Width = old.Width * BattleHudLayout.NumberWidth(2) / BattleHudLayout.NumberWidth(_oldNumber.Digits) });
        }

        // The layer has the width of two digits.
        _number.Layer.Place(number with { Width = number.Width * BattleHudLayout.NumberWidth(2) / BattleHudLayout.NumberWidth(_number.Digits) });
    }

    private static HudPlace Filled(HudPlace bar, float part) => bar with { Width = bar.Width * MathHelper.Clamp(part, 0, 1) };

    /// <summary>From the distance to the edge to the left of the panel.</summary>
    private HudPlace Side(HudPlace place) => _isMirrored ? place with { X = -place.X - place.Width } : place;
}
