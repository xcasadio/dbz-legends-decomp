using System.Globalization;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>The names the converter gives the elements and the sprites of the display.</summary>
public static class BattleHudElements
{
    public const string Gauge = "gauge", GaugeBar = "gaugeBar", GaugeTeam1 = "gaugeTeam1";
    public const string Record = "record", RecordNumber = "recordNumber", RecordTens = "recordTens", RecordUnits = "recordUnits";

    // The parts of a panel, after its name.
    public const string Portrait = "Portrait", Body = "Body", Health = "Health", Ki = "Ki", Connect = "Connect", Target = "Target",
        FirstNumber = "Number1", SecondNumber = "Number2", Tens = "Tens", Units = "Units";

    public static string Panel(int seat) => "panel" + (seat + 1).ToString(CultureInfo.InvariantCulture);

    public static string Letter(int index) => "recordLetter" + (index + 1).ToString(CultureInfo.InvariantCulture);

    /// <summary>The colours of a team, twice, so that they scroll without an end.</summary>
    public static string Colors(int team, int copy) => $"gaugeColors{team}{(copy == 0 ? "a" : "b")}";

    /// <summary>The bright frame of the gauge that a team filled.</summary>
    public static string FullGauge(int team) => $"gaugeFull{team}";

    public static string DigitSprite(int digit) => "hud-digit-" + digit.ToString(CultureInfo.InvariantCulture);
}

/// <summary>Moves the elements when they are drawn, without a new layout. Writing the value an element has costs nothing.</summary>
internal static class HudDrawing
{
    /// <summary>Draws an element at a place of its layer.</summary>
    /// <param name="isMirrored">Its left and right are exchanged.</param>
    public static void Place(this MGElement element, HudPlace place, bool isMirrored = false)
    {
        var scale = new Vector2(place.Width / element.PreferredWidth!.Value, place.Height / element.PreferredHeight!.Value);
        element.RenderTransform.Scale = isMirrored ? scale with { X = -scale.X } : scale;
        element.RenderTransform.Translation = new Vector2(isMirrored ? place.X + place.Width : place.X, place.Y);
    }

    public static void Show(this MGElement element, bool isShown) => element.Opacity = isShown ? 1 : 0;

    /// <summary>Shows a number of one or two digits.</summary>
    public static void Show(MGImage tens, MGImage units, int number)
    {
        tens.Show(number >= 10);
        if (number >= 10)
            tens.SourceName = BattleHudElements.DigitSprite(number / 10 % 10);
        units.SourceName = BattleHudElements.DigitSprite(number % 10);
    }
}
