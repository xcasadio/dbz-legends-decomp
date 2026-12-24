using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsGame.Menus;
using MGUI.Core.UI.Animation;
using MGUI.Core.UI.Animation.Composition;
using MGUI.Core.UI.Animation.KeyFrames;
using MGUI.Core.UI.Animation.Targets;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the choice of the VS mode, whose rules are in <see cref="VsModeSelectScreen"/>. The entrance is that of
/// FUN_8002a178 @ 0x8002A178, the way back to the mode menu that of FUN_8002a6f8 @ 0x8002A6F8, and what comes from the choice
/// of the teams that of RunVsModeScreen @ 0x80030EF8.
/// </summary>
public static class VsModeSelectUiWriter
{
    public const string ScreenName = "VsModeSelect";
    public const string CancelCommandName = "Cancel";
    public const string OpenFromTeamsCommandName = "OpenFromTeams";
    public const string WidenAnimationName = "Widen";

    /// <summary>Where the player comes from.</summary>
    public const string ArrivalParameter = "arrival";
    public const string FromMenu = "menu";
    public const string FromTeams = "teams";

    public const string BackgroundElement = "background";
    public const string TitleElement = "title";

    private const string FileName = "vs_mode_select";
    private const float FullScale = 0x1000;
    private const float FullLevel = 0x80;

    public static readonly string ScreenRelativePath = VsScreens.PathOf(FileName, ".uiscreen");

    /// <summary>The row at its normal colour, shown over the dimmed one while it has the focus.</summary>
    public static string LightElement(VsMode mode) => VsModeSelectScreen.RowElement(mode) + "Focus";

    public static void Write(VsSelectSource source, OptionsScreenSource menus)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(menus);
        VsScreens.Save(FileName, BuildWindow(source, menus), BuildScreen(source));
    }

    /// <summary>The pictures of the entrance from the mode menu, and of the way back to it.</summary>
    public static int EntrancePictures(VsSelectConstants constants) => constants.Get("entrance.end") / constants.Get("entrance.step");

    /// <summary>The pictures in which the rows make way for the panels of the teams, whose growth has as many.</summary>
    internal static int ShrinkPictures(VsSelectConstants constants) => constants.Get("panel.growCount");

    // From back to front.
    private static UIScreenNode BuildWindow(VsSelectSource source, OptionsScreenSource menus)
    {
        UIScreenNode window = TitleScreenUiWriter.Window(source.ScreenSize);
        var panel = new UIScreenNode("OverlayPanel");
        window.AddChild(panel);

        UIScreenNode back = VsScreens.Layer("backgroundLayer");
        back.AddChild(OptionsScreenUiWriter.Image(source.Sprite("vs-background")).Named(BackgroundElement).Hidden());
        back.AddChild(OptionsScreenUiWriter.Image(menus.Sprite("menu-band")));
        panel.AddChild(back);

        UIScreenNode front = VsScreens.Layer("front");
        foreach (VsMode mode in Enum.GetValues<VsMode>())
            front.AddChild(RowButton(source, mode));
        front.AddChild(OptionsScreenUiWriter.Image(source.Sprite("vs-title")).Named(TitleElement).Widened(0));
        front.AddChild(OptionsScreenUiWriter.Image(menus.Sprite("menu-logo")));
        panel.AddChild(front);
        return window;
    }

    private static UIScreenNode RowButton(VsSelectSource source, VsMode mode)
    {
        OptionsSprite sprite = source.Sprite("vs-row-" + VsSelectSource.Modes[(int)mode]);
        UIScreenNode button = OptionsScreenUiWriter.ImageButton(VsModeSelectScreen.RowElement(mode), sprite).Widened(0);
        button.SetProperty("CommandName", VsModeSelectScreen.ChooseCommand(mode));
        var images = new UIScreenNode("OverlayPanel");
        button.AddChild(images);
        UIScreenNode dimmed = OptionsScreenUiWriter.PlainImage(sprite);
        dimmed.SetProperty("TextureColor", OptionsScreenUiWriter.Gray((int)MathF.Round(255 * source.Constants.Get("row.startLevel") / FullLevel)));
        images.AddChild(dimmed);
        // Every row is dimmed until the screen takes the input.
        images.AddChild(OptionsScreenUiWriter.PlainImage(sprite).Named(LightElement(mode)).Hidden());
        return button;
    }

    private static UIScreenAsset BuildScreen(VsSelectSource source)
    {
        UIScreenAsset screen = VsScreens.Screen(ScreenName, FileName, source.ScreenSize, typeof(VsModeSelectScreen));
        screen.FocusWrap = UIScreenFocusWrap.Vertical;
        screen.NavigationDirections = UIScreenNavigationDirections.Vertical;
        screen.CancelCommand = CancelCommandName;
        screen.Parameters.Add(VsScreens.Parameter(ArrivalParameter, FromMenu, FromTeams));
        screen.OnOpenCommandByParameter = VsScreens.Choice(ArrivalParameter,
            (FromMenu, VsScreens.OpenCommandName), (FromTeams, OpenFromTeamsCommandName));
        foreach (VsMode mode in Enum.GetValues<VsMode>())
            screen.FocusMarkers.Add(new UIScreenFocusMarkerData { Element = VsModeSelectScreen.RowElement(mode), Marker = LightElement(mode) });

        int entrance = EntrancePictures(source.Constants);
        int shrink = ShrinkPictures(source.Constants);
        string[] rows = Enum.GetValues<VsMode>().Select(VsModeSelectScreen.RowElement).ToArray();
        UIScreenActionData[] lights = Enum.GetValues<VsMode>().Select(mode => VsScreens.Show(LightElement(mode), entrance)).ToArray();

        // The background holds the wait: the animation that widens the title and the rows ends with it.
        screen.UICommands.Add(VsScreens.Command(VsScreens.OpenCommandName,
        [
            VsScreens.RemoveVeil(), VsScreens.Play(WidenAnimationName), VsScreens.Opacity(BackgroundElement, 0, 1, 0, entrance), .. lights, VsScreens.Wait(),
        ]));
        screen.UICommands.Add(VsScreens.Command(OpenFromTeamsCommandName,
        [
            VsScreens.Show(BackgroundElement, 0), VsScreens.Widen(TitleElement, 1, 1, 0, 0),
            .. rows.Select(row => VsScreens.Widen(row, 0, 1, 0, entrance)), .. lights, VsScreens.Wait(),
        ]));
        screen.UICommands.Add(VsScreens.Command(CancelCommandName,
        [
            .. rows.Append(TitleElement).Select(element => VsScreens.Widen(element, 1, 0, 0, entrance)),
            VsScreens.Opacity(BackgroundElement, 1, 0, 0, entrance), VsScreens.Wait(),
            VsScreens.Open(ModeSelectUiWriter.ReturnScreenName, ModeSelectUiWriter.RowParameter, ModeSelectUiWriter.VersusRow), VsScreens.Close(),
        ]));
        foreach (VsMode mode in Enum.GetValues<VsMode>())
        {
            screen.UICommands.Add(VsScreens.Command(VsModeSelectScreen.ChooseCommand(mode),
            [
                .. rows.Select(row => VsScreens.Widen(row, 1, 0, 0, shrink)), VsScreens.Wait(),
                VsScreens.Open(VsTeamSelectUiWriter.ScreenName), VsScreens.Close(),
            ]));
        }

        screen.UIAnimations.Add(new UIScreenAnimationData { Name = WidenAnimationName, Animation = BuildWiden(source.Constants, rows.Append(TitleElement)) });
        return screen;
    }

    // Past their size, then back to it.
    private static JObject BuildWiden(VsSelectConstants constants, IEnumerable<string> widened)
    {
        int pictures = EntrancePictures(constants);
        int growing = constants.Get("entrance.widenUntil") / constants.Get("entrance.step");
        float widest = growing * constants.Get("entrance.widenStep") / FullScale;
        if (widest + (pictures - growing) * constants.Get("entrance.shrinkStep") / FullScale != 1)
            throw new InvalidDataException("SELECT.EXE: the rows of the choice of the VS mode do not come to their full size.");

        var elements = new Dictionary<UIAnimation, string>();
        var storyboard = new UIStoryboard();
        foreach (string element in widened)
        {
            var widen = new UIKeyFrameAnimation<Vector2>(UIBuiltInAnimationTargets.Paths.RenderTransformScale)
            {
                Track = new UIKeyFrameTrack<Vector2>
                {
                    { 0, new Vector2(0, 1) }, { growing / (float)pictures, new Vector2(widest, 1) }, { 1, Vector2.One },
                },
                Duration = TimeSpan.FromSeconds(OptionsScreenMotion.Seconds(pictures)),
            };
            storyboard.Add(widen);
            elements.Add(widen, element);
        }

        return JObject.Parse(UIAnimationSerializer.Serialize(storyboard, elements));
    }
}
