using MGUI.Core.UI;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>Draws the banner of the longest chain: "HiCONNECT" comes from the left and its number from the right.</summary>
internal sealed class BattleRecordView
{
    private readonly BattleHudViewModel _model;
    private readonly MGElement _banner, _numberLayer;
    private readonly MGElement[] _letters;
    private readonly MGImage _tens, _units;
    private int _number;
    private float _move, _growth;

    public BattleRecordView(Func<string, MGElement> find, BattleHudViewModel model)
    {
        _model = model;
        _banner = find(BattleHudElements.Record);
        _numberLayer = find(BattleHudElements.RecordNumber);
        _letters = Enumerable.Range(0, BattleHudLayout.RecordLetters.Length).Select(index => find(BattleHudElements.Letter(index))).ToArray();
        _tens = (MGImage)find(BattleHudElements.RecordTens);
        _units = (MGImage)find(BattleHudElements.RecordUnits);
        Update(0);
    }

    public void Update(float seconds)
    {
        _move = BattleHudLayout.Advance(_move, _model.IsRecordShown, seconds, BattleHudLayout.MoveSeconds);
        _banner.Show(_move > 0);
        _numberLayer.Show(_move > 0);
        if (_move <= 0)
            return;

        if (_number != _model.Record)
        {
            _number = _model.Record;
            _growth = 0;
            HudDrawing.Show(_tens, _units, _number);
        }

        _growth = BattleHudLayout.Advance(_growth, _model.IsRecordShown && _move >= 1, seconds, BattleHudLayout.RecordGrowSeconds);
        for (int i = 0; i < _letters.Length; i++)
            _letters[i].RenderTransform.Translation = new Vector2(BattleHudLayout.LetterX(i, _move), BattleHudLayout.RecordTop);
        (HudPlace tens, HudPlace units) = BattleHudLayout.RecordDigits(_move, _growth);
        _tens.Place(tens);
        _units.Place(units);
    }
}
