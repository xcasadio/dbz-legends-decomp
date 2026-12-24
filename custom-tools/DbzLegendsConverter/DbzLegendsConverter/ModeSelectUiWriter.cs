using CasaEngine.EditorServices;
using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.EditorServices.ScreenEditor.Xaml;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.UI.MGUI;
using MGUI.Core.UI.Animation;
using MGUI.Core.UI.Animation.Composition;
using MGUI.Core.UI.Animation.KeyFrames;
using MGUI.Core.UI.Animation.Targets;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the mode select menu: its XAML and its <c>.uiscreen</c> envelope, with the engine's own serializers. It is two
/// screens, the same menu with two entrances: the whole one, and the short one that comes back from the options. The three rows
/// are buttons; the light image of a row and its portrait are the focus markers of the row. The entrance is that of
/// BuildModeMenuScreen @ 0x8002EA8C, the balls are those of RunModeMenu @ 0x800283A0. Every duration is in seconds
/// (<see cref="ModeSelectMotion"/>, <see cref="ModeSelectOrbit"/>).
/// </summary>
public static class ModeSelectUiWriter
{
    public const string ScreenName = "ModeSelect";

    /// <summary>The menu the player comes back to from another screen, on the row <see cref="RowParameter"/> names.</summary>
    public const string ReturnScreenName = "ModeSelectReturn";
    public const string OpenCommandName = "Open";
    public const string OptionsCommandName = "Options";
    public const string VersusCommandName = "Versus";
    public const string BallsAnimationName = "Balls";
    public const string WallsAnimationName = "Walls";

    public const string BallsElement = "balls";
    public const string WallsElement = "walls";
    public const string WallDownElement = "wallDown";
    public const string WallUpElement = "wallUp";
    public const string WallLeftElement = "wallLeft";
    public const string WallRightElement = "wallRight";
    public const string BandElement = "band";
    public const string CopiesElement = "copies";
    public const string PanelElement = "panel";
    public const string RowsElement = "rows";
    public const string TitleElement = "title";
    public const string LogoElement = "logo";
    public const string LogoCopiesElement = "logoCopies";
    public const string FlashElement = "flash";

    /// <summary>The row <see cref="ReturnScreenName"/> starts on: <see cref="OptionsRow"/>, its default, or <see cref="VersusRow"/>.</summary>
    public const string RowParameter = "row";
    public const string OptionsRow = "options";
    public const string VersusRow = "versus";

    public static readonly string ScreenRelativePath = PathOf(ScreenName, ".uiscreen");
    public static readonly string ReturnScreenRelativePath = PathOf(ReturnScreenName, ".uiscreen");

    public static string RowElement(string row) => row + "Row";

    /// <summary>The row at its normal colour, shown over the dimmed one while it has the focus.</summary>
    public static string LightElement(string row) => row + "RowFocus";

    public static string PortraitElement(string row) => row + "Portrait";

    /// <param name="number">From 1, like the stars of the ball.</param>
    public static string BallElement(int number) => $"ball{number}";

    public static string LogoCopyElement(int copy) => $"logoCopy{copy}";

    public static string TitleCopyElement(int copy) => $"titleCopy{copy}";

    public static string PlateElement(int row, int copy) => $"plate{row}{copy}";

    public static string PanelCopyElement(int copy) => $"panelCopy{copy}";

    /// <param name="optionsTarget">The screen the row of the options opens.</param>
    /// <param name="versus">How the menu leaves for the choice of the VS mode; null leaves the row of the VS mode without effect.</param>
    public static void Write(ModeSelectSource source, string optionsTarget, VsSelectConstants? versus = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, TitleScreenUiWriter.ScreensDirectory));
        foreach (string name in new[] { ScreenName, ReturnScreenName })
        {
            File.WriteAllText(Path.Combine(EngineEnvironment.ProjectPath, PathOf(name, ".xaml")),
                new UIScreenXamlSerializer().Serialize(BuildDocument(source, isReturn: name == ReturnScreenName, hasVersus: versus is not null)));

            UIScreenAsset screen = BuildScreen(source, name, optionsTarget, versus);
            EditorAssetWriterService.SaveAsset(PathOf(name, ".uiscreen"), screen);
            EditorAssetCatalogService.Add(screen.Id, name, PathOf(name, ".uiscreen"));
        }
    }

    private static string PathOf(string screenName, string extension)
        => Path.Combine(TitleScreenUiWriter.ScreensDirectory, (screenName == ScreenName ? "mode_select" : "mode_select_return") + extension);

    // From back to front, as the game sorts its sprites. A delayed animation writes nothing before its delay ends, so each
    // element is here where, and as, its entrance starts.
    private static UIScreenDocument BuildDocument(ModeSelectSource source, bool isReturn, bool hasVersus)
    {
        UIScreenNode window = TitleScreenUiWriter.Window(source.Options.ScreenSize);
        var panel = new UIScreenNode("OverlayPanel");
        window.AddChild(panel);

        panel.AddChild(Balls(source));
        UIScreenNode band = TitleScreenUiWriter.Canvas(BandElement);
        if (!isReturn)
        {
            panel.AddChild(Walls(source));
            Hidden(band);
        }

        band.AddChild(Image(source, "menu-band"));
        panel.AddChild(band);
        if (!isReturn)
            panel.AddChild(Copies(source));

        UIScreenNode marble = Moved(TitleScreenUiWriter.Canvas(PanelElement), isReturn ? PanelAway(source) : PanelStart(source));
        marble.AddChild(Image(source, "mode-panel"));
        foreach (string row in ModeSelectSource.Rows)
            marble.AddChild(Image(source, "mode-portrait-" + row, PortraitElement(row)));
        panel.AddChild(marble);

        UIScreenNode rows = Moved(TitleScreenUiWriter.Canvas(RowsElement), isReturn ? RowsAway(source) : RowStart(source));
        foreach (string row in ModeSelectSource.Rows)
            rows.AddChild(RowButton(source, row, isLit: isReturn, hasVersus));
        panel.AddChild(rows);

        UIScreenNode title = Moved(TitleScreenUiWriter.Canvas(TitleElement), isReturn ? TitleAway(source) : TitleStart(source));
        title.AddChild(Image(source, "mode-title"));
        panel.AddChild(title);

        UIScreenNode logo = TitleScreenUiWriter.Canvas(LogoElement + "Layer");
        logo.AddChild(isReturn ? Image(source, "menu-logo", LogoElement) : Logo(source, LogoElement));
        panel.AddChild(logo);
        if (!isReturn)
            AddLogoCopiesAndFlash(source, panel);

        var document = new UIScreenDocument();
        document.SetRoot(window);
        return document;
    }

    private static void AddLogoCopiesAndFlash(ModeSelectSource source, UIScreenNode panel)
    {
        UIScreenNode logoCopies = TitleScreenUiWriter.Canvas(LogoCopiesElement);
        for (int copy = 1; copy <= source.Motion.LogoCopyCount; copy++)
            logoCopies.AddChild(Logo(source, LogoCopyElement(copy)));
        panel.AddChild(logoCopies);

        var flash = new UIScreenNode("OverlayPanel") { Name = FlashElement };
        flash.SetProperty("Background", "White");
        panel.AddChild(Hidden(flash));
    }

    private static UIScreenNode Balls(ModeSelectSource source)
    {
        UIScreenNode balls = TitleScreenUiWriter.Canvas(BallsElement);
        ModeSelectOrbit orbit = source.Orbit;
        OptionsSprite image = source.Sprite("mode-ball");

        // The game draws the first ball over the others, and the stars over their ball.
        for (int ball = source.Constants.BallCount - 1; ball >= 0; ball--)
        {
            UIScreenNode group = Moved(TitleScreenUiWriter.Canvas(BallElement(ball + 1)), orbit.Place(ball, 0));
            group.AddChild(OptionsScreenUiWriter.Image(image));
            for (int star = 0; star <= ball; star++)
            {
                OptionsSprite sprite = source.Star(ball, star);
                group.AddChild(OptionsScreenUiWriter.Image(sprite with { Position = sprite.Position + image.Position }));
            }

            balls.AddChild(group);
        }

        return balls;
    }

    // The bands that fall and rise, then those that slide under the band that stays.
    private static UIScreenNode Walls(ModeSelectSource source)
    {
        ModeSelectConstants constants = source.Constants;
        UIScreenNode walls = TitleScreenUiWriter.Canvas(WallsElement);
        UIScreenNode down = Moved(TitleScreenUiWriter.Canvas(WallDownElement), new Vector2(0, -source.Motion.WallDistance));
        UIScreenNode up = Moved(TitleScreenUiWriter.Canvas(WallUpElement), new Vector2(0, source.Motion.WallDistance));
        for (int band = 0; band < constants.Get("wall.end") - constants.Get("wall.first"); band++)
            (band % 2 == 0 ? down : up).AddChild(Band(source, constants.Get("wall.startX") + band * source.Motion.BandSpacing));

        UIScreenNode left = Hidden(TitleScreenUiWriter.Canvas(WallLeftElement));
        // A canvas does not count what is left of it in its size, and its clip moves with it: it would cut the band that comes in.
        left.SetProperty("ClipToBounds", "False");
        foreach (string x in new[] { "wall.left0X", "wall.left1X" })
            left.AddChild(Band(source, constants.Get(x)));
        UIScreenNode right = Hidden(TitleScreenUiWriter.Canvas(WallRightElement));
        for (int band = 0; band < 5; band++)
            right.AddChild(Band(source, constants.Get($"wall.right{band}X")));

        foreach (UIScreenNode group in new[] { down, up, left, right })
            walls.AddChild(group);
        return walls;
    }

    private static UIScreenNode Band(ModeSelectSource source, int x)
    {
        OptionsSprite band = source.Sprite("menu-band");
        return OptionsScreenUiWriter.Image(band with { Position = new Point(source.Options.ScreenSize.X / 2 + x, band.Position.Y) });
    }

    // What the panel, the rows and the title leave behind them, the last one of each on top.
    private static UIScreenNode Copies(ModeSelectSource source)
    {
        ModeSelectMotion motion = source.Motion;
        Point center = new(source.Options.ScreenSize.X / 2, source.Options.ScreenSize.Y / 2);
        UIScreenNode copies = TitleScreenUiWriter.Canvas(CopiesElement);
        OptionsSprite panel = source.Sprite("mode-panel");
        for (int copy = motion.PanelCopies.Count - 1; copy >= 0; copy--)
            Add(PanelCopyElement(copy), panel with { Position = new Point(panel.Position.X, center.Y + motion.PanelCopies[copy].Y) });

        OptionsSprite plate = source.Sprite("mode-plate");
        for (int row = 0; row < ModeSelectSource.Rows.Count; row++)
        {
            int top = source.Sprite("mode-row-" + ModeSelectSource.Rows[row]).Position.Y;
            for (int copy = motion.Plates.Count - 1; copy >= 0; copy--)
                Add(PlateElement(row, copy), plate with { Position = new Point(center.X + motion.Plates[copy].X, top) }, source.PlateLevel);
        }

        OptionsSprite title = source.Sprite("mode-title");
        for (int copy = motion.TitleCopies.Count - 1; copy >= 0; copy--)
            Add(TitleCopyElement(copy), title with { Position = new Point(center.X + motion.TitleCopies[copy].X, title.Position.Y) });
        return copies;

        void Add(string name, OptionsSprite sprite, int level = byte.MaxValue)
        {
            UIScreenNode image = Hidden(OptionsScreenUiWriter.Image(sprite));
            image.Name = name;
            if (level != byte.MaxValue)
                image.SetProperty("TextureColor", Grey(level));
            copies.AddChild(image);
        }
    }

    private static UIScreenNode RowButton(ModeSelectSource source, string row, bool isLit, bool hasVersus)
    {
        OptionsSprite sprite = source.Sprite("mode-row-" + row);
        UIScreenNode button = OptionsScreenUiWriter.ImageButton(RowElement(row), sprite);
        if (row == OptionsRow)
            button.SetProperty("CommandName", OptionsCommandName);
        else if (row == VersusRow && hasVersus)
            button.SetProperty("CommandName", VersusCommandName);
        var images = new UIScreenNode("OverlayPanel");
        button.AddChild(images);
        UIScreenNode dimmed = OptionsScreenUiWriter.PlainImage(sprite);
        dimmed.SetProperty("TextureColor", Grey(source.DimmedRowLevel));
        images.AddChild(dimmed);

        // In the whole entrance every row is dimmed until the menu takes the input.
        UIScreenNode light = OptionsScreenUiWriter.PlainImage(sprite);
        if (!isLit)
            Hidden(light);
        light.Name = LightElement(row);
        images.AddChild(light);
        return button;
    }

    // The logo shrinks around its bottom-right corner, its point (mx, my) in the game.
    private static UIScreenNode Logo(ModeSelectSource source, string name)
    {
        UIScreenNode logo = Hidden(Image(source, "menu-logo", name));
        string scale = OptionsScreenUiWriter.Text(source.Motion.LogoStartScale);
        string distance = OptionsScreenUiWriter.Text(source.Motion.LogoDistance);
        logo.SetProperty("RenderTransform", $"<RenderTransform Translation=\"{distance},{distance}\" Scale=\"{scale},{scale}\" Origin=\"1,1\" />", "xaml");
        return logo;
    }

    private static UIScreenNode Image(ModeSelectSource source, string sprite, string name = "")
    {
        UIScreenNode image = OptionsScreenUiWriter.Image(source.Sprite(sprite));
        if (name.Length > 0)
            image.Name = name;
        return image;
    }

    private static UIScreenNode Hidden(UIScreenNode node)
    {
        node.SetProperty("Opacity", "0");
        return node;
    }

    private static UIScreenNode Moved(UIScreenNode node, Vector2 offset)
    {
        node.SetProperty("RenderTransform",
            $"<RenderTransform Translation=\"{OptionsScreenUiWriter.Text(offset.X)},{OptionsScreenUiWriter.Text(offset.Y)}\" />", "xaml");
        return node;
    }

    private static string Grey(int level) => $"#{level:X2}{level:X2}{level:X2}";

    // Where the title, the rows and the panel come from, from their place.
    private static Vector2 TitleStart(ModeSelectSource source) => new(source.Constants.Get("title.startX") - source.Motion.TitleEnd, 0);

    private static Vector2 RowStart(ModeSelectSource source) => new(source.Constants.Get("row.startX") - source.Motion.RowEnd, 0);

    private static Vector2 PanelStart(ModeSelectSource source) => new(0, source.Constants.Get("panel.startY") - source.Motion.PanelEnd);

    // Where they go to make way for the options screen, and come back from.
    private static Vector2 TitleAway(ModeSelectSource source) => new(0, source.Motion.TitleLeaveDistance);

    private static Vector2 RowsAway(ModeSelectSource source) => new(source.Motion.RowLeaveDistance, 0);

    private static Vector2 PanelAway(ModeSelectSource source) => new(source.Motion.PanelLeaveDistance, 0);

    private static UIScreenAsset BuildScreen(ModeSelectSource source, string name, string optionsTarget, VsSelectConstants? versus)
    {
        bool isReturn = name == ReturnScreenName;
        var screen = new UIScreenAsset
        {
            Name = name,
            SourceXamlFile = Path.GetFileName(PathOf(name, ".xaml")),
            PreviewResolution = source.Options.ScreenSize,
            IsModal = true,
            FillView = true,
            DefaultFocus = isReturn ? string.Empty : RowElement(ModeSelectSource.Rows[0]),
            FocusWrap = UIScreenFocusWrap.Vertical,
            NavigationDirections = UIScreenNavigationDirections.Vertical,
            OnOpenCommand = OpenCommandName,
        };
        if (isReturn)
        {
            screen.Parameters.Add(VsScreens.Parameter(RowParameter, OptionsRow, VersusRow));
            screen.DefaultFocusByParameter = VsScreens.Choice(RowParameter, (OptionsRow, RowElement(OptionsRow)), (VersusRow, RowElement(VersusRow)));
        }

        foreach (string row in ModeSelectSource.Rows)
        {
            screen.FocusMarkers.Add(new UIScreenFocusMarkerData { Element = RowElement(row), Marker = LightElement(row) });
            screen.FocusMarkers.Add(new UIScreenFocusMarkerData { Element = RowElement(row), Marker = PortraitElement(row) });
        }

        screen.UICommands.Add(isReturn ? BuildReturn(source) : BuildEntrance(source));
        screen.UICommands.Add(BuildLeave(source, OptionsCommandName, MovedByOptions(source), source.Motion.LeaveFrames, optionsTarget));
        if (versus is not null)
        {
            screen.UICommands.Add(BuildLeave(source, VersusCommandName, MovedByVersus(versus), VsModeSelectUiWriter.EntrancePictures(versus),
                VsModeSelectUiWriter.ScreenName));
        }

        if (!isReturn)
            screen.UIAnimations.Add(new UIScreenAnimationData { Name = WallsAnimationName, Animation = BuildWalls(source.Motion) });
        screen.UIAnimations.Add(new UIScreenAnimationData { Name = BallsAnimationName, Animation = BuildBalls(source) });
        return screen;
    }

    // The list waits for the end of the entrance, and the input waits with it. The balls come then, from out of the screen.
    private static UIScreenCommandData BuildEntrance(ModeSelectSource source)
    {
        ModeSelectMotion motion = source.Motion;
        var open = new UIScreenCommandData { Name = OpenCommandName };

        // The title screen leaves its black veil over the UI; here all is black at the start.
        open.Actions.Add(TitleScreenUiWriter.Fade(Color.Transparent, Color.Transparent, 0));

        Move(WallDownElement, new Vector2(0, -motion.WallDistance), 0, motion.WallFrames);
        Move(WallUpElement, new Vector2(0, motion.WallDistance), 0, motion.WallFrames);
        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.PlayAnimation, Target = WallsAnimationName });
        Show(WallDownElement, motion.MoveStart, isVisible: false);
        Show(WallUpElement, motion.MoveStart, isVisible: false);
        Show(WallLeftElement, motion.MoveStart);
        Show(WallRightElement, motion.MoveStart);
        Show(BandElement, motion.MoveStart);

        Move(TitleElement, TitleStart(source), motion.MoveStart, motion.TitleEndFrame);
        Move(RowsElement, RowStart(source), motion.MoveStart, motion.RowEndFrame);
        Move(PanelElement, PanelStart(source), motion.MoveStart, motion.PanelEndFrame);
        for (int copy = 0; copy < motion.TitleCopies.Count; copy++)
            Show(TitleCopyElement(copy), motion.TitleCopies[copy].Frame);
        for (int row = 0; row < ModeSelectSource.Rows.Count; row++)
        {
            for (int copy = 0; copy < motion.Plates.Count; copy++)
                Show(PlateElement(row, copy), motion.Plates[copy].Frame);
        }

        for (int copy = 0; copy < motion.PanelCopies.Count; copy++)
            Show(PanelCopyElement(copy), motion.PanelCopies[copy].Frame);

        AddLogo(LogoElement, 0);
        for (int copy = 1; copy <= motion.LogoCopyCount; copy++)
            AddLogo(LogoCopyElement(copy), copy);

        // The white hides the change to the menu at rest, then uncovers it.
        foreach (string layer in new[] { WallsElement, CopiesElement, LogoCopiesElement })
            Show(layer, motion.FlashStart, isVisible: false);
        open.Actions.Add(OptionsScreenUiWriter.Animate(FlashElement, UIBuiltInAnimationTargets.Paths.Opacity, new UIScreenAnimationValue(1f),
            new UIScreenAnimationValue(0f), OptionsScreenMotion.Seconds(motion.FlashStart), OptionsScreenMotion.Seconds(motion.EntranceFrames - motion.FlashStart)));
        foreach (string row in ModeSelectSource.Rows)
            Show(LightElement(row), motion.EntranceFrames);

        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.PlayAnimation, Target = BallsAnimationName });
        return open;

        void Move(string element, Vector2 from, int start, int end)
            => open.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.RenderTransformTranslation, from, Vector2.Zero, start, end - start));

        void Show(string element, int frame, bool isVisible = true)
            => open.Actions.Add(OptionsScreenUiWriter.Animate(element, UIBuiltInAnimationTargets.Paths.Opacity,
                null, new UIScreenAnimationValue(isVisible ? 1f : 0f), OptionsScreenMotion.Seconds(frame), 0));

        // A copy is late by its number; the flash hides them all before the last ones reach their place.
        void AddLogo(string element, int late)
        {
            int start = motion.LogoStart + late;
            Show(element, late == 0 ? start + 1 : start);
            AddCut(element, UIBuiltInAnimationTargets.Paths.RenderTransformTranslation, new Vector2(motion.LogoDistance), Vector2.Zero,
                start, motion.LogoPlaced - motion.LogoStart);
            AddCut(element, UIBuiltInAnimationTargets.Paths.RenderTransformScale, new Vector2(motion.LogoStartScale), Vector2.One,
                start, motion.LogoEnd - motion.LogoStart);
        }

        void AddCut(string element, string property, Vector2 from, Vector2 to, int start, int frames)
        {
            int shown = Math.Min(frames, motion.FlashStart - start);
            open.Actions.Add(Animate(element, property, from, Vector2.Lerp(from, to, shown / (float)frames), start, shown));
        }
    }

    // The band and the logo stay: the options screen shows them at the same place.
    private static UIScreenCommandData BuildReturn(ModeSelectSource source)
    {
        // A world can open the menu with this screen, after a battle.
        UIScreenCommandData open = VsScreens.Command(OpenCommandName, VsScreens.RemoveVeil());
        foreach ((string element, Vector2 away) in MovedByOptions(source))
            open.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.RenderTransformTranslation, away, Vector2.Zero, 0, source.Motion.ReturnFrames));
        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        open.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.PlayAnimation, Target = BallsAnimationName });
        return open;
    }

    // The game drives the balls away from the centre; an animation cannot start from where they are, so they fade out.
    private static UIScreenCommandData BuildLeave(
        ModeSelectSource source, string command, IEnumerable<(string Element, Vector2 Away)> moved, int frames, string target)
    {
        var leave = new UIScreenCommandData { Name = command };
        foreach ((string element, Vector2 away) in moved)
            leave.Actions.Add(Animate(element, UIBuiltInAnimationTargets.Paths.RenderTransformTranslation, Vector2.Zero, away, 0, frames));
        leave.Actions.Add(OptionsScreenUiWriter.Animate(BallsElement, UIBuiltInAnimationTargets.Paths.Opacity,
            new UIScreenAnimationValue(1f), new UIScreenAnimationValue(0f), 0, OptionsScreenMotion.Seconds(frames)));
        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.WaitAnimations });
        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.OpenScreen, Target = target });
        leave.Actions.Add(new UIScreenActionData { Type = UIScreenActionType.CloseScreen });
        return leave;
    }

    private static IEnumerable<(string Element, Vector2 Away)> MovedByOptions(ModeSelectSource source) => new[]
    {
        (TitleElement, TitleAway(source)),
        (RowsElement, RowsAway(source)),
        (PanelElement, PanelAway(source)),
    };

    // FUN_8002a178 moves the menu away while the next screen comes; here one follows the other.
    private static IEnumerable<(string Element, Vector2 Away)> MovedByVersus(VsSelectConstants versus)
    {
        int pictures = VsModeSelectUiWriter.EntrancePictures(versus);
        return
        [
            (TitleElement, new Vector2(0, pictures * versus.Get("entrance.titleStep"))),
            (RowsElement, new Vector2(pictures * versus.Get("entrance.rowStep"), 0)),
            (PanelElement, new Vector2(pictures * versus.Get("entrance.panelStep"), 0)),
        ];
    }

    private static UIScreenActionData Animate(string element, string property, Vector2 from, Vector2 to, int start, int frames)
        => OptionsScreenUiWriter.Animate(element, property, new UIScreenAnimationValue(new[] { from.X, from.Y }),
            new UIScreenAnimationValue(new[] { to.X, to.Y }), OptionsScreenMotion.Seconds(start), OptionsScreenMotion.Seconds(frames));

    // The bands slide by one band, again and again: each time, every band takes the place of the one before it.
    private static JObject BuildWalls(ModeSelectMotion motion)
    {
        UIPropertyAnimation<Vector2> Slide(int distance) => new(UIBuiltInAnimationTargets.Paths.RenderTransformTranslation)
        {
            From = Vector2.Zero,
            To = new Vector2(distance, 0),
            Delay = Time(motion.MoveStart),
            Duration = Time(ModeSelectMotion.GroupFrames),
            RepeatCount = motion.WallSlides - 1, // The first one is not counted.
        };

        UIPropertyAnimation<Vector2> left = Slide(motion.BandSpacing);
        UIPropertyAnimation<Vector2> right = Slide(-motion.BandSpacing);
        return Serialize(new UIStoryboard { left, right },
            new Dictionary<UIAnimation, string> { [left] = WallLeftElement, [right] = WallRightElement });
    }

    private static JObject BuildBalls(ModeSelectSource source)
    {
        ModeSelectOrbit orbit = source.Orbit;
        var elements = new Dictionary<UIAnimation, string>();
        var balls = new UIStoryboard { RepeatForever = true };
        for (int ball = 0; ball < source.Constants.BallCount; ball++)
        {
            var track = new UIKeyFrameTrack<Vector2>();
            foreach ((double frame, Vector2 place) in orbit.Keys(ball))
                track.Add((float)(frame / orbit.CycleFrames), Rounded(place));

            var move = new UIKeyFrameAnimation<Vector2>(UIBuiltInAnimationTargets.Paths.RenderTransformTranslation)
            {
                Track = track,
                Duration = Time(orbit.CycleFrames),
            };
            balls.Add(move);
            elements.Add(move, BallElement(ball + 1));
        }

        return Serialize(balls, elements);
    }

    // Hundredths of a pixel, to keep the file short.
    private static Vector2 Rounded(Vector2 place) => new(MathF.Round(place.X, 2), MathF.Round(place.Y, 2));

    private static TimeSpan Time(int frames) => TimeSpan.FromSeconds(frames / TitleExeConstants.NtscNonInterlacedRefreshHz);

    private static JObject Serialize(UIAnimation root, Dictionary<UIAnimation, string> elements)
        => JObject.Parse(UIAnimationSerializer.Serialize(root, elements));
}
