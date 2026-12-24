using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>A place on the screen, in pixels of the console.</summary>
public readonly record struct HudPlace(float X, float Y, float Width, float Height)
{
    public static HudPlace Lerp(HudPlace from, HudPlace to, float amount) => new(
        MathHelper.Lerp(from.X, to.X, amount), MathHelper.Lerp(from.Y, to.Y, amount),
        MathHelper.Lerp(from.Width, to.Width, amount), MathHelper.Lerp(from.Height, to.Height, amount));
}

/// <summary>
/// Where the parts of the display of a battle are, and when they move. The values are those of VS.EXE for its screen of 320 by
/// 240. A place of a panel is counted from the point the game places it at, toward the middle of the screen: the panels of
/// team 2 are the mirror of those of team 1.
/// </summary>
public static class BattleHudLayout
{
    public const int PanelsPerTeam = 3;

    /// <summary>The layers of the two teams are the halves of the screen of the console, held at the edges of the view.</summary>
    public const int SideWidth = 160, SideHeight = 240;

    // 0x80083E1C: the places of the panels, from the edge of their side, and the one out of the screen.
    public const float PanelEdge = 10, FirstRow = 50, RowDistance = 40;
    public static readonly Vector2 HiddenPanel = new(-140, 80);

    /// <summary>Durations of the game, in steps of 0.05 s: 8 to change place (0x8005B1BC), 4 to grow, 8 to turn over, 5 for the
    /// number to come out, 6 to change it (0x80058338).</summary>
    public const float MoveSeconds = 0.4f, GrowSeconds = 0.2f, TurnSeconds = 0.4f, NumberOutSeconds = 0.25f, NumberChangeSeconds = 0.3f;

    /// <summary>The colours of a full gauge change at every step.</summary>
    public const float BlinkSeconds = 0.05f;

    // The two sizes of a panel and its parts: 0x80057A7C, 0x80058120. Y is counted from the middle for the panel, the head and
    // the target, and from the top of the panel for what is on it.
    public static readonly PanelParts Small = new(
        Panel: new(0, -10, 64, 18), Portrait: new(0, -23, 31, 31), Target: new(64, -13, 21, 21),
        Health: new(33, 3, 27, 5), Ki: new(33, 10, 27, 5), Connect: new(27, 3, 37, 12), NumberTop: 0, NumberScale: 2 / 3f);
    public static readonly PanelParts Large = new(
        Panel: new(0, -12, 98, 24), Portrait: new(0, -36, 48, 48), Target: new(98, -20, 32, 32),
        Health: new(50, 3, 41, 7), Ki: new(50, 13, 41, 7), Connect: new(41, 0, 57, 16), NumberTop: -7, NumberScale: 1);

    /// <summary>The digits of a number overlap.</summary>
    public const int DigitWidth = 24, DigitHeight = 32, DigitDistance = 16;

    // 0x80058338 and its table at 0x80083FB4: where the number is while it comes out from under the panel, one place per step.
    private static readonly (float X, float Y, float Scale)[] NumberOut =
        [(-16, 10, 0.5f), (-10, 10, 0.5f), (-4, 10, 0.5f), (2, 10, 0.5f), (8, 4, 0.75f), (0, 0, 1)];

    // 0x80059E94: the frame of the gauge, and its bar in the frame.
    public const int GaugeWidth = 160, GaugeTop = 194, GaugeHeight = 32, GaugeFrameWidth = 80;
    public const int GaugeBarX = 16, GaugeBarY = 5, GaugeBarWidth = 128, GaugeBarHeight = 16;

    /// <summary>How far down the gauge leaves (0x8005C6E4: from 194 to at least 263, by 8), and its speed.</summary>
    public const float GaugeHiddenDistance = 72, GaugePixelsPerSecond = 160;

    // 0x80084220 and 0x80084234: the banner of the longest chain.
    public const string RecordLetters = "hiconnect";
    public const int LetterSize = 16, RecordTop = 168;
    private const float RecordHiddenX = -32, RecordX = 16, RecordSteps = 8;

    /// <summary>The number of the banner grows once the banner is in its place.</summary>
    public const float RecordGrowSeconds = 0.1f;

    // How far the banner is at each step: the letters come together, then they spread. The game stops before the end of the
    // second move, so the letters stay close to each other.
    private static readonly float[] RecordStack = [0, 0.5f, 0.75f, 5 / 6f, 0.875f, 1, 1, 1, 1];
    private static readonly float[] RecordSpread = [0, 0, 0, 0, 0, 0.5f, 0.75f, 5 / 6f, 5 / 6f];

    /// <summary>The parts of a panel at one of its sizes.</summary>
    public sealed record PanelParts(HudPlace Panel, HudPlace Portrait, HudPlace Target, HudPlace Health, HudPlace Ki, HudPlace Connect,
        float NumberTop, float NumberScale)
    {
        /// <param name="growth">0 for the small panel, 1 for the large one.</param>
        public static PanelParts At(float growth) => growth <= 0 ? Small : growth >= 1 ? Large : new PanelParts(
            HudPlace.Lerp(Small.Panel, Large.Panel, growth), HudPlace.Lerp(Small.Portrait, Large.Portrait, growth),
            HudPlace.Lerp(Small.Target, Large.Target, growth), HudPlace.Lerp(Small.Health, Large.Health, growth),
            HudPlace.Lerp(Small.Ki, Large.Ki, growth), HudPlace.Lerp(Small.Connect, Large.Connect, growth),
            MathHelper.Lerp(Small.NumberTop, Large.NumberTop, growth), MathHelper.Lerp(Small.NumberScale, Large.NumberScale, growth));
    }

    /// <summary>The point of a panel, from the edge of its side.</summary>
    public static Vector2 PanelPoint(bool isShown, int row) => isShown ? new Vector2(PanelEdge, FirstRow + row * RowDistance) : HiddenPanel;

    /// <summary>The part of its height a panel keeps while it turns over: none in the middle.</summary>
    /// <param name="turn">0 with the bars, 1 with the number.</param>
    public static float TurnHeight(float turn) => Math.Abs(1 - 2 * turn);

    /// <summary>The place of something on a panel that turns over around its middle.</summary>
    public static HudPlace OnPanel(HudPlace part, HudPlace panel, float height) => new(part.X, (panel.Y + part.Y) * height, part.Width, part.Height * height);

    /// <summary>A target keeps its feet on the lower edge of the panel.</summary>
    public static HudPlace TargetPlace(PanelParts parts, float height)
    {
        float bottom = parts.Panel.Y + parts.Panel.Height;
        return parts.Target with { Y = parts.Target.Y - bottom * (1 - height) };
    }

    /// <summary>The place of a whole number beside the panel.</summary>
    /// <param name="digits">1 or 2.</param>
    /// <param name="output">0 under the panel, 1 in its place.</param>
    public static HudPlace NumberPlace(PanelParts parts, int digits, float output)
    {
        (float x, float y, float scale) = At(NumberOut, output);
        scale *= parts.NumberScale;
        return new HudPlace(parts.Panel.Width + x * parts.NumberScale, parts.Panel.Y + parts.NumberTop + y * parts.NumberScale,
            NumberWidth(digits) * scale, DigitHeight * scale);
    }

    /// <summary>A new number replaces the old one from the far side: the old one narrows on the near side.</summary>
    public static (HudPlace Old, HudPlace New) NumberChange(HudPlace old, HudPlace @new, float amount) => (
        old with { Width = old.Width * (1 - amount) },
        @new with { X = @new.X + @new.Width * (1 - amount), Width = @new.Width * amount });

    public static int NumberWidth(int digits) => DigitWidth + (digits - 1) * DigitDistance;

    /// <summary>The left of a letter of the banner, from the left of the view.</summary>
    /// <param name="move">0 out of the screen, 1 in its place.</param>
    public static float LetterX(int letter, float move) => MathHelper.Lerp(RecordHiddenX, RecordX, At(RecordStack, move)) + LetterSize * letter * At(RecordSpread, move);

    /// <summary>The places of the two digits of the banner, from the left of the half of team 2.</summary>
    /// <param name="growth">0 while the banner moves, then up to 1.</param>
    public static (HudPlace Tens, HudPlace Units) RecordDigits(float move, float growth)
    {
        float stack = At(RecordStack, move), spread = At(RecordSpread, move);
        float Edge(float hidden, float middle, float end) => hidden + (middle - hidden) * stack + (end - middle) * spread - SideWidth;
        HudPlace Digit(float left, float right, float growLeft, float growRight) => new(left - growLeft * growth, RecordTop - 8 * growth,
            right - left + (growLeft + growRight) * growth, LetterSize + 16 * growth);
        return (Digit(Edge(336, 272, 258), Edge(352, 288, 272), 14, 2), Digit(Edge(352, 288, 272), Edge(368, 304, 298), 2, 14));
    }

    /// <summary>Goes from one state to another in a time, from 0 to 1 or back.</summary>
    public static float Advance(float value, bool isUp, float seconds, float duration)
        => MathHelper.Clamp(value + (isUp ? seconds : -seconds) / duration, 0, 1);

    private static float At(float[] steps, float amount)
    {
        float place = MathHelper.Clamp(amount, 0, 1) * RecordSteps;
        int first = Math.Min((int)place, steps.Length - 2);
        return MathHelper.Lerp(steps[first], steps[first + 1], place - first);
    }

    private static (float X, float Y, float Scale) At((float X, float Y, float Scale)[] steps, float amount)
    {
        float place = MathHelper.Clamp(amount, 0, 1) * (steps.Length - 1);
        int first = Math.Min((int)place, steps.Length - 2);
        ((float x, float y, float scale), (float nextX, float nextY, float nextScale)) = (steps[first], steps[first + 1]);
        float part = place - first;
        return (MathHelper.Lerp(x, nextX, part), MathHelper.Lerp(y, nextY, part), MathHelper.Lerp(scale, nextScale, part));
    }
}
