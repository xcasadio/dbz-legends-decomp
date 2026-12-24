using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Battle.Hud;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the screen of a battle, whose class is <see cref="BattleHudScreen"/>. The data place the parts as they are at rest
/// (<see cref="BattleHudLayout"/>), so that the preview of the editor shows the display; the class moves them. The screen takes
/// neither the focus nor the inputs: the players keep directing their fighters under it.
/// </summary>
public static class BattleHudUiWriter
{
    private const string FileName = "battle_hud";

    public static readonly string ScreenRelativePath = VsScreens.PathOf(FileName, ".uiscreen");

    private static readonly Point PanelSize = new(0x60, 0x18), ConnectSize = new(0x38, 0x10), BarSize = new(8, 8),
        DigitSize = new(BattleHudLayout.DigitWidth, BattleHudLayout.DigitHeight), PortraitSize = new(FaceLoader.Size, FaceLoader.Size),
        LetterSize = new(BattleHudLayout.LetterSize, BattleHudLayout.LetterSize),
        FrameSize = new(BattleHudLayout.GaugeFrameWidth, BattleHudLayout.GaugeHeight),
        GaugeBarSize = new(BattleHudLayout.GaugeBarWidth, BattleHudLayout.GaugeBarHeight);

    /// <param name="screenSize">The display of the console, in which the screen is written.</param>
    public static void Write(Point screenSize)
    {
        UIScreenAsset screen = VsScreens.Screen(BattleHudScreen.ScreenName, FileName, screenSize, typeof(BattleHudScreen));
        screen.IsModal = false;
        VsScreens.Save(FileName, BuildWindow(screenSize), screen);
    }

    private static UIScreenNode BuildWindow(Point screenSize)
    {
        UIScreenNode window = TitleScreenUiWriter.Window(screenSize);
        window.SetProperty("Background", "Transparent");
        window.SetProperty("IsHitTestVisible", "False");
        var root = new UIScreenNode("OverlayPanel");
        root.SetProperty("IsHitTestVisible", "False");
        window.AddChild(root);

        // The gauge is under the banner and the panels.
        root.AddChild(Gauge());
        UIScreenNode[] sides = [Side("team1", "Left"), Side("team2", "Right")];
        foreach (UIScreenNode side in sides)
            root.AddChild(side);
        (UIScreenNode banner, UIScreenNode number) = Banner();
        sides[0].AddChild(banner);
        sides[1].AddChild(number);
        // The first panel of a team is over the others.
        for (int seat = BattleSeats.Count - 1; seat >= 0; seat--)
            sides[BattleSeats.TeamOf(seat)].AddChild(Panel(seat));
        return window;
    }

    private static UIScreenNode Side(string name, string alignment)
        => Aligned(Layer(name, new Point(BattleHudLayout.SideWidth, BattleHudLayout.SideHeight)), alignment, "Top");

    /// <summary>The parts from the back to the front, as the game draws them.</summary>
    private static UIScreenNode Panel(int seat)
    {
        bool isMirrored = BattleSeats.TeamOf(seat) == 1;
        int row = seat % BattleSeats.TeamSize;
        string name = BattleHudElements.Panel(seat), team = isMirrored ? "team2" : "team1";
        BattleHudLayout.PanelParts parts = row == 0 ? BattleHudLayout.Large : BattleHudLayout.Small;

        UIScreenNode panel = Layer(name, new Point(BattleHudLayout.SideWidth, FaceLoader.Size));
        Vector2 point = BattleHudLayout.PanelPoint(true, row);
        Transform(panel, isMirrored ? new Vector2(BattleHudLayout.SideWidth - point.X, point.Y) : point, Vector2.One);

        void Add(string part, string sprite, Point size, HudPlace place, bool isFlipped)
        {
            UIScreenNode image = Image(name + part, sprite, size);
            Place(image, size, isMirrored ? place with { X = -place.X - place.Width } : place, isFlipped);
            panel.AddChild(image);
        }

        foreach (string number in new[] { BattleHudElements.SecondNumber, BattleHudElements.FirstNumber })
            panel.AddChild(Number(name + number));
        Add(BattleHudElements.Body, "hud-panel-" + team, PanelSize, parts.Panel, isMirrored);
        Add(BattleHudElements.Portrait, FighterPortraits.SpriteName(seat + 1, FighterExpression.Normal), PortraitSize, parts.Portrait, isMirrored);
        Add(BattleHudElements.Ki, "hud-ki-bar", BarSize, BattleHudLayout.OnPanel(parts.Ki, parts.Panel, 1), false);
        Add(BattleHudElements.Health, "hud-health-bar", BarSize, BattleHudLayout.OnPanel(parts.Health, parts.Panel, 1), false);
        Add(BattleHudElements.Target, FighterPortraits.SpriteName((seat + BattleSeats.TeamSize) % BattleSeats.Count + 1, FighterExpression.Normal),
            PortraitSize, parts.Target, !isMirrored);
        Add(BattleHudElements.Connect, "hud-connect-" + team, ConnectSize, BattleHudLayout.OnPanel(parts.Connect, parts.Panel, 1), false);
        panel.Children[^1].Hidden();
        return panel;
    }

    /// <summary>Two digits on a layer that moves and narrows as a whole. The units are over the tens.</summary>
    private static UIScreenNode Number(string name)
    {
        UIScreenNode number = Layer(name, new Point(BattleHudLayout.NumberWidth(2), BattleHudLayout.DigitHeight)).Hidden();
        number.AddChild(Image(name + BattleHudElements.Tens, BattleHudElements.DigitSprite(0), DigitSize));
        UIScreenNode units = Image(name + BattleHudElements.Units, BattleHudElements.DigitSprite(0), DigitSize);
        Transform(units, new Vector2(BattleHudLayout.DigitDistance, 0), Vector2.One);
        number.AddChild(units);
        return number;
    }

    private static UIScreenNode Gauge()
    {
        UIScreenNode gauge = Aligned(Layer(BattleHudElements.Gauge,
            new Point(BattleHudLayout.GaugeWidth, BattleHudLayout.SideHeight - BattleHudLayout.GaugeTop)), "Center", "Bottom");

        UIScreenNode bar = Clip(BattleHudElements.GaugeBar);
        bar.SetProperty("CanvasLeft", BattleHudLayout.GaugeBarX.ToString());
        bar.SetProperty("CanvasTop", BattleHudLayout.GaugeBarY.ToString());
        gauge.AddChild(bar);
        AddColors(bar, 2, 0);
        UIScreenNode team1 = Clip(BattleHudElements.GaugeTeam1);
        const float half = BattleHudLayout.GaugeBarWidth / 2f;
        Transform(team1, new Vector2(-half, 0), Vector2.One);
        AddColors(team1, 1, half);
        bar.AddChild(team1);

        // The frame is over its bar.
        gauge.AddChild(Frame("gaugeFrame", "hud-gauge-frame"));
        gauge.AddChild(Frame(BattleHudElements.FullGauge(1), "hud-gauge-full-team1").Hidden());
        gauge.AddChild(Frame(BattleHudElements.FullGauge(2), "hud-gauge-full-team2").Hidden());
        return gauge;

        UIScreenNode Clip(string name)
        {
            UIScreenNode clip = Layer(name, GaugeBarSize);
            clip.SetProperty("ClipToBounds", "True");
            return clip;
        }

        static UIScreenNode Frame(string name, string sprite)
        {
            UIScreenNode frame = Layer(name, new Point(BattleHudLayout.GaugeWidth, BattleHudLayout.GaugeHeight));
            frame.AddChild(Image(name + "Left", sprite + "-left", FrameSize));
            UIScreenNode right = Image(name + "Right", sprite + "-right", FrameSize);
            right.SetProperty("CanvasLeft", BattleHudLayout.GaugeFrameWidth.ToString());
            frame.AddChild(right);
            return frame;
        }

        static void AddColors(UIScreenNode layer, int team, float x)
        {
            for (int copy = 0; copy < 2; copy++)
            {
                UIScreenNode colors = Image(BattleHudElements.Colors(team, copy), "hud-gauge-team" + team, GaugeBarSize);
                Transform(colors, new Vector2(x + (team == 1 ? -copy : copy) * BattleHudLayout.GaugeBarWidth, 0), Vector2.One);
                layer.AddChild(colors);
            }
        }
    }

    private static (UIScreenNode Letters, UIScreenNode Number) Banner()
    {
        UIScreenNode banner = Layer(BattleHudElements.Record, new Point(BattleHudLayout.SideWidth, BattleHudLayout.SideHeight)).Hidden();
        for (int i = 0; i < BattleHudLayout.RecordLetters.Length; i++)
        {
            UIScreenNode letter = Image(BattleHudElements.Letter(i), "hud-letter-" + BattleHudLayout.RecordLetters[i], LetterSize);
            Transform(letter, new Vector2(BattleHudLayout.LetterX(i, 1), BattleHudLayout.RecordTop), Vector2.One);
            banner.AddChild(letter);
        }

        UIScreenNode number = Layer(BattleHudElements.RecordNumber, new Point(BattleHudLayout.SideWidth, BattleHudLayout.SideHeight)).Hidden();
        (HudPlace tens, HudPlace units) = BattleHudLayout.RecordDigits(1, 1);
        foreach ((string name, HudPlace place) in new[] { (BattleHudElements.RecordTens, tens), (BattleHudElements.RecordUnits, units) })
        {
            UIScreenNode digit = Image(name, BattleHudElements.DigitSprite(0), DigitSize);
            Place(digit, DigitSize, place, false);
            number.AddChild(digit);
        }

        return (banner, number);
    }

    private static UIScreenNode Layer(string name, Point size) => Sized(VsScreens.Layer(name), size);

    private static UIScreenNode Image(string name, string sprite, Point size)
    {
        UIScreenNode image = Sized(new UIScreenNode("Image") { Name = name }, size);
        image.SetProperty("SourceName", sprite);
        image.SetProperty("Stretch", "Fill");
        return image;
    }

    private static UIScreenNode Sized(UIScreenNode node, Point size)
    {
        node.SetProperty("Width", size.X.ToString());
        node.SetProperty("Height", size.Y.ToString());
        return node;
    }

    private static UIScreenNode Aligned(UIScreenNode node, string horizontal, string vertical)
    {
        node.SetProperty("HorizontalAlignment", horizontal);
        node.SetProperty("VerticalAlignment", vertical);
        return node;
    }

    private static void Place(UIScreenNode node, Point size, HudPlace place, bool isFlipped)
    {
        var scale = new Vector2(place.Width / size.X, place.Height / size.Y);
        Transform(node, new Vector2(isFlipped ? place.X + place.Width : place.X, place.Y), isFlipped ? scale with { X = -scale.X } : scale);
    }

    private static void Transform(UIScreenNode node, Vector2 translation, Vector2 scale)
        => OptionsScreenUiWriter.SetTransform(node, $"Translation=\"{Pair(translation)}\" Scale=\"{Pair(scale)}\"");

    private static string Pair(Vector2 value) => $"{OptionsScreenUiWriter.Text(value.X)},{OptionsScreenUiWriter.Text(value.Y)}";
}
