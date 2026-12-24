using CasaEngine.EditorServices.ScreenEditor.DocumentModel;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Menus;
using MGUI.Core.UI.Animation;
using MGUI.Core.UI.Animation.Composition;
using MGUI.Core.UI.Animation.KeyFrames;
using MGUI.Core.UI.Animation.Targets;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the choice of the teams, whose rules are in <see cref="VsTeamSelectScreen"/>, and its values. No element takes the
/// focus: each player has a cursor. The moves are those of RunVsTeamSelect @ 0x80031E98, and those of the departure of
/// <see cref="VsDepartureMotion"/>.
/// </summary>
public static class VsTeamSelectUiWriter
{
    public const string ScreenName = "VsTeamSelect";
    public const string BallsAnimationName = "Balls";
    public const string StartElement = "start";

    /// <summary>The ball that grows in the centre until it covers the screen.</summary>
    public const string CentreBallElement = "centreBall";

    private const string FileName = "vs_team_select";

    // A jump takes this part of a picture, far less than the time between two images of the screen.
    private const float JumpPictures = 0.001f;

    public static readonly string ScreenRelativePath = VsScreens.PathOf(FileName, ".uiscreen");
    public static readonly string SettingsRelativePath
        = Path.Combine(BattleFlightDataWriter.Directory, BattleData.TeamSelectSettingsName + ".typeddata");

    /// <param name="number">From 1, like the stars of the ball.</param>
    public static string BallElement(int number) => $"ball{number}";

    public static void Write(VsSelectSource source, ModeSelectSource modeSelect)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(modeSelect);
        var departure = new VsDepartureMotion(source.Constants, modeSelect.Constants);
        VsScreens.Save(FileName, BuildWindow(source, modeSelect), BuildScreen(source, departure));
        BattleFlightDataWriter.Save(SettingsRelativePath, BattleData.TeamSelectSettingsSchema, Settings(source, modeSelect.Options.Motion, departure),
            TitleExeConstants.NtscNonInterlacedRefreshHz, ConverterInputs.SelectExe);
    }

    /// <summary>The game stops the music at once when the balls have covered the screen; here it fades out while they burst (a
    /// choice of the project).</summary>
    public static TeamSelectSettings Settings(VsSelectSource source, OptionsScreenMotion motion, VsDepartureMotion departure)
    {
        int fadeStart = departure.OrbitStart + departure.OrbitPictures;
        return new TeamSelectSettings
        {
            RepeatDelaySeconds = motion.RepeatDelay,
            RepeatIntervalSeconds = motion.RepeatInterval,
            DimmedLevel = source.DimmedLevel,
            MusicFadeDelaySeconds = OptionsScreenMotion.Seconds(fadeStart),
            MusicFadeSeconds = OptionsScreenMotion.Seconds(departure.TotalPictures - fadeStart),
        };
    }

    // From back to front. The balls cover everything.
    private static UIScreenNode BuildWindow(VsSelectSource source, ModeSelectSource modeSelect)
    {
        UIScreenNode window = TitleScreenUiWriter.Window(source.ScreenSize);
        var panel = new UIScreenNode("OverlayPanel");
        window.AddChild(panel);

        UIScreenNode back = VsScreens.Layer("backgroundLayer");
        back.AddChild(OptionsScreenUiWriter.Image(source.Sprite("vs-background")));
        back.AddChild(OptionsScreenUiWriter.Image(modeSelect.Options.Sprite("menu-band")));
        panel.AddChild(back);

        UIScreenNode teams = VsScreens.Layer("teams");
        for (int team = 0; team < VsSelectSource.TeamCount; team++)
        {
            teams.AddChild(At("vs-panel", source.PanelPosition(team), VsTeamSelectScreen.PanelElement(team)).Widened(0));
            teams.AddChild(At("vs-plate-1p", source.PlatePosition(team), VsTeamSelectScreen.PlateElement(team)).Hidden());
            for (int column = 0; column < source.PlaceCount; column++)
                teams.AddChild(At("vs-place-empty", source.PlacePosition(team, column), Place(source, team, column)).Hidden());
            teams.AddChild(At("vs-done", source.PlacePosition(team, source.PlaceCount), VsTeamSelectScreen.DoneElement(team)).Hidden());
        }

        panel.AddChild(teams);
        UIScreenNode front = VsScreens.Layer("front");
        front.AddChild(OptionsScreenUiWriter.Image(source.Sprite("vs-title")));
        front.AddChild(OptionsScreenUiWriter.Image(modeSelect.Options.Sprite("menu-logo")));
        front.AddChild(OptionsScreenUiWriter.Image(source.Sprite("vs-start")).Named(StartElement).Widened(0));
        panel.AddChild(front);

        // The game draws the first ball over the others.
        UIScreenNode balls = VsScreens.Layer("balls");
        for (int ball = modeSelect.Constants.BallCount - 1; ball >= 0; ball--)
            balls.AddChild(Ball(modeSelect, ball, BallElement(ball + 1)));
        balls.AddChild(Ball(modeSelect, 0, CentreBallElement));
        panel.AddChild(balls);
        return window;

        UIScreenNode At(string sprite, Point position, string name)
            => OptionsScreenUiWriter.Image(source.Sprite(sprite) with { Position = position }).Named(name);
    }

    private static string Place(VsSelectSource source, int team, int column) => VsTeamSelectScreen.PlaceElement(team * source.PlaceCount + column);

    // A ball with its stars, in a box of its size at the centre of the screen: it grows around its middle.
    private static UIScreenNode Ball(ModeSelectSource source, int ball, string name)
    {
        OptionsSprite image = source.Sprite("mode-ball");
        UIScreenNode group = VsScreens.Layer(name).Hidden();
        group.SetProperty("Width", OptionsScreenUiWriter.Text(image.Source.Width));
        group.SetProperty("Height", OptionsScreenUiWriter.Text(image.Source.Height));
        group.SetProperty("CanvasLeft", OptionsScreenUiWriter.Text(image.Position.X));
        group.SetProperty("CanvasTop", OptionsScreenUiWriter.Text(image.Position.Y));
        group.SetProperty("RenderTransform", "<RenderTransform Origin=\"0.5,0.5\" />", "xaml");
        group.AddChild(OptionsScreenUiWriter.Image(image with { Position = Point.Zero }));
        for (int star = 0; star <= ball; star++)
            group.AddChild(OptionsScreenUiWriter.Image(source.Star(ball, star)));
        return group;
    }

    private static UIScreenAsset BuildScreen(VsSelectSource source, VsDepartureMotion departure)
    {
        UIScreenAsset screen = VsScreens.Screen(ScreenName, FileName, source.ScreenSize, typeof(VsTeamSelectScreen));
        // Its players use the actions of the game, and in a running game a modal screen keeps the keyboard from them.
        screen.IsModal = false;
        screen.OnOpenCommand = VsScreens.OpenCommandName;
        VsSelectConstants constants = source.Constants;
        int[] teams = Enumerable.Range(0, VsSelectSource.TeamCount).ToArray();
        int grow = constants.Get("panel.growCount");

        // The panels, their plates, their places from left to right, then 設定終了.
        int plate = constants.Get("plate.fadeEnd") / constants.Get("plate.fadeStep");
        int portrait = constants.Get("portrait.fadeCount");
        int places = grow + plate;
        int done = places + portrait * source.PlaceCount;
        var open = VsScreens.Command(VsScreens.OpenCommandName, VsScreens.RemoveVeil());
        foreach (int team in teams)
        {
            open.Actions.Add(VsScreens.Widen(VsTeamSelectScreen.PanelElement(team), 0, 1, 0, grow));
            open.Actions.Add(VsScreens.Opacity(VsTeamSelectScreen.PlateElement(team), 0, 1, grow, plate));
            for (int column = 0; column < source.PlaceCount; column++)
                open.Actions.Add(VsScreens.Opacity(Place(source, team, column), 0, 1, places + column * portrait, portrait));
            open.Actions.Add(VsScreens.Opacity(VsTeamSelectScreen.DoneElement(team), 0, 1, done, constants.Get("done.fadeCount")));
        }

        open.Actions.Add(VsScreens.Wait());
        screen.UICommands.Add(open);

        var back = new UIScreenCommandData { Name = VsTeamSelectScreen.BackCommand };
        foreach (int team in teams)
        {
            back.Actions.Add(VsScreens.Hide(VsTeamSelectScreen.PlateElement(team)));
            back.Actions.Add(VsScreens.Hide(VsTeamSelectScreen.DoneElement(team)));
            for (int column = 0; column < source.PlaceCount; column++)
                back.Actions.Add(VsScreens.Hide(Place(source, team, column)));
            back.Actions.Add(VsScreens.Widen(VsTeamSelectScreen.PanelElement(team), 1, 0, 0, grow));
        }

        back.Actions.Add(VsScreens.Wait());
        back.Actions.Add(VsScreens.Open(VsModeSelectUiWriter.ScreenName, VsModeSelectUiWriter.ArrivalParameter, VsModeSelectUiWriter.FromTeams));
        back.Actions.Add(VsScreens.Close());
        screen.UICommands.Add(back);

        // The class asks for the battle when this list ends. The ball of the centre is the last to move: it holds the wait.
        int centre = departure.BurstStart + departure.CentreStart;
        screen.UICommands.Add(VsScreens.Command(VsTeamSelectScreen.StartCommand,
            VsScreens.Play(BallsAnimationName), VsScreens.Widen(StartElement, 0, 1, 0, departure.PlatePictures),
            VsScreens.Show(CentreBallElement, centre + 1),
            VsScreens.Scale(CentreBallElement, Vector2.One, new Vector2(departure.CentreEndScale), centre, departure.CentrePictures), VsScreens.Wait()));
        screen.UIAnimations.Add(new UIScreenAnimationData { Name = BallsAnimationName, Animation = BuildBalls(departure) });
        return screen;
    }

    private static JObject BuildBalls(VsDepartureMotion departure)
    {
        var elements = new Dictionary<UIAnimation, string>();
        var storyboard = new UIStoryboard();
        for (int ball = 0; ball < departure.BallCount; ball++)
        {
            string element = BallElement(ball + 1);
            var place = new UIKeyFrameTrack<Vector2>();
            var scale = new UIKeyFrameTrack<Vector2>();
            var opacity = new UIKeyFrameTrack<float> { { 0, 0 } };
            for (int picture = 0; picture < departure.OrbitPictures; picture++)
                Key(departure.OrbitStart + picture, departure.Orbit(ball, picture));
            Switch(departure.OrbitStart, isShown: true);
            Switch(departure.OrbitStart + departure.OrbitPictures, isShown: false);

            if (ball > 0)
            {
                // It moves and grows evenly: two keys are enough.
                int start = departure.BurstStart + departure.BurstDelay(ball);
                Key(start - JumpPictures, departure.Orbit(ball, departure.OrbitPictures - 1));
                Key(start, departure.Burst(ball, 0));
                Key(departure.TotalPictures, departure.Burst(ball, departure.TotalPictures - start));
                Switch(start, isShown: true);
                opacity.Add(1, 1);
            }
            else
            {
                Key(departure.TotalPictures, departure.Orbit(ball, departure.OrbitPictures - 1));
                opacity.Add(1, 0);
            }

            Add(UIBuiltInAnimationTargets.Paths.RenderTransformTranslation, place);
            Add(UIBuiltInAnimationTargets.Paths.RenderTransformScale, scale);
            Add(UIBuiltInAnimationTargets.Paths.Opacity, opacity);

            void Key(float picture, (Vector2 Place, float Scale) state)
            {
                place.Add(picture / departure.TotalPictures, new Vector2(MathF.Round(state.Place.X, 2), MathF.Round(state.Place.Y, 2)));
                scale.Add(picture / departure.TotalPictures, new Vector2(MathF.Round(state.Scale, 4)));
            }

            void Switch(int picture, bool isShown)
            {
                opacity.Add((picture - JumpPictures) / departure.TotalPictures, isShown ? 0 : 1);
                opacity.Add(picture / (float)departure.TotalPictures, isShown ? 1 : 0);
            }

            void Add<T>(string property, UIKeyFrameTrack<T> track)
            {
                var animation = new UIKeyFrameAnimation<T>(property)
                {
                    Track = track,
                    Duration = TimeSpan.FromSeconds(OptionsScreenMotion.Seconds(departure.TotalPictures)),
                };
                storyboard.Add(animation);
                elements.Add(animation, element);
            }
        }

        return JObject.Parse(UIAnimationSerializer.Serialize(storyboard, elements));
    }
}
