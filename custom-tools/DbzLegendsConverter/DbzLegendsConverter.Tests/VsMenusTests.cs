using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using CasaEngine.Framework.UI;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>One conversion of the menus, whose screens the tests then open.</summary>
public sealed class ConvertedMenus : IDisposable
{
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public ConvertedMenus() => TestProject.WriteMenus(Output);

    public string Output { get; } = Path.Combine(Path.GetTempPath(), $"dbz-vs-menus-{Guid.NewGuid():N}");

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        if (Directory.Exists(Output))
            Directory.Delete(Output, recursive: true);
    }
}

/// <summary>
/// Plays the screens of the VS mode as they are written, with their class, on a headless desktop, with gamepads and a keyboard,
/// against the times and the places of the game (docs/VS_SELECT_STUDY.md).
/// </summary>
public sealed class VsMenusTests : IClassFixture<ConvertedMenus>, IDisposable
{
    private const double Picture = 1 / TitleExeConstants.NtscNonInterlacedRefreshHz;

    private readonly string _output;
    private readonly ScreenHost _host;

    public VsMenusTests(ConvertedMenus menus)
    {
        _output = menus.Output;
        _host = new ScreenHost(_output, Path.Combine(_output, $"player-{Guid.NewGuid():N}"));
    }

    public void Dispose() => _host.Dispose();

    private MGElement Element(string name) => _host.Window(_host.Top).GetElementByName(name);

    private MGImage Image(string name) => (MGImage)Element(name);

    private bool IsShown(string name)
    {
        for (MGElement? element = Element(name); element != null; element = element.Parent)
        {
            if (element.Opacity == 0 || element.Visibility != Visibility.Visible)
                return false;
        }

        return true;
    }

    /// <summary>Steps until the list of the top screen ends; gives the time it took.</summary>
    private double Finish(int rate = 60)
    {
        DataDrivenScreen screen = _host.Top;
        double start = _host.Time.TotalSeconds;
        do
            _host.Step(1.0 / rate);
        while (_host.Top == screen && screen.IsCommandSuspended && _host.Time.TotalSeconds - start < 20);
        return _host.Time.TotalSeconds - start;
    }

    private void Tap(Keys key)
    {
        _host.Step(0.01, key);
        _host.Step(0.01);
    }

    private void Tap(int pad, Buttons button)
    {
        _host.HeldButtons[pad] = [button];
        _host.Step(0.01);
        _host.HeldButtons.Remove(pad);
        _host.Step(0.01);
    }

    private void OpenReady(string screen)
    {
        _host.Open(screen);
        Finish();
        Assert.False(_host.Top.IsCommandSuspended);
    }

    private void OpenTeams(VsMode mode)
    {
        _host.Session.RememberChoice(mode, _host.Session.Places);
        OpenReady(VsTeamSelectUiWriter.ScreenName);
    }

    private TeamSelection Selection => ((VsTeamSelectScreen)_host.Top).Selection;

    private VsMode Lit => Assert.Single(Enum.GetValues<VsMode>(), mode => IsShown(VsModeSelectUiWriter.LightElement(mode)));

    // ---- The mode menu ----

    [Fact]
    public void The_row_of_the_VS_mode_leads_to_its_menu()
    {
        _host.Open(ModeSelectUiWriter.ScreenName);
        Finish();
        Tap(Keys.Down);
        Tap(Keys.Enter);
        Finish();

        Assert.Equal(new[] { "open:VsModeSelect", "close" }, _host.Calls);
        Assert.Single(_host.Desktop.Windows);
        Assert.Equal(VsModeSelectUiWriter.ScreenName, _host.TopName);
    }

    [Theory]
    [InlineData("options")]
    [InlineData("versus")]
    public void The_mode_menu_comes_back_on_the_row_it_is_given(string row)
    {
        _host.Open(ModeSelectUiWriter.ReturnScreenName, new Dictionary<string, string> { [ModeSelectUiWriter.RowParameter] = row });
        Finish();
        Assert.Equal(row, Assert.Single(ModeSelectSource.Rows, candidate => IsShown(ModeSelectUiWriter.LightElement(candidate))));
        Assert.False(_host.IsVeilBlack);
    }

    // ---- The choice of the mode ----

    [Theory]
    [InlineData(null, 1, VsMode.PlayerVsAi)]
    [InlineData(null, 2, VsMode.PlayerVsPlayer)]
    [InlineData(VsMode.PlayerVsPlayer, 1, VsMode.PlayerVsAi)]
    [InlineData(VsMode.PlayerVsPlayer, 2, VsMode.PlayerVsPlayer)]
    [InlineData(VsMode.AiVsAi, 1, VsMode.AiVsAi)]
    public void The_first_row_depends_on_the_last_mode_and_on_the_gamepads(VsMode? last, int pads, VsMode expected)
    {
        if (pads == 2)
            _host.GamePads.Add(2);
        if (last is { } mode)
            _host.Session.RememberChoice(mode, _host.Session.Places);
        OpenReady(VsModeSelectUiWriter.ScreenName);
        Assert.Equal(expected, Lit);
    }

    [Fact]
    public void The_modes_go_around()
    {
        OpenReady(VsModeSelectUiWriter.ScreenName);
        foreach (VsMode mode in new[] { VsMode.AiVsAi, VsMode.PlayerVsPlayer, VsMode.PlayerVsAi })
        {
            Tap(Keys.Down);
            Assert.Equal(mode, Lit);
        }

        Tap(Keys.Up);
        Assert.Equal(VsMode.PlayerVsPlayer, Lit);
    }

    // FUN_8002a178: +0x200 a picture for 24 pictures, then -0x400 for 8.
    [Fact]
    public void The_rows_and_the_title_widen_past_their_size_with_the_game()
    {
        _host.Open(VsModeSelectUiWriter.ScreenName);
        _host.Step(0.000001);
        Assert.False(_host.IsVeilBlack);
        string[] widened = [VsModeSelectUiWriter.TitleElement, .. Enum.GetValues<VsMode>().Select(VsModeSelectScreen.RowElement)];
        for (int picture = 1; picture < 32; picture++)
        {
            _host.Step(Picture);
            double scale = picture <= 24 ? picture * 0x200 / 4096.0 : 3 - (picture - 24) * 0x400 / 4096.0;
            Assert.All(widened, name => Assert.Equal(new Vector2((float)scale, 1), Element(name).RenderTransform.Scale, new Near(0.01f)));
            Assert.Equal(picture / 32.0, Element(VsModeSelectUiWriter.BackgroundElement).Opacity, 0.01);
            Assert.All(Enum.GetValues<VsMode>(), mode => Assert.False(IsShown(VsModeSelectUiWriter.LightElement(mode))));
        }
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_entrance_and_the_way_back_last_the_same_time_at_every_rate(int rate)
    {
        _host.Open(VsModeSelectUiWriter.ScreenName);
        Assert.InRange(Finish(rate), 0.534, 0.536 + 1.0 / rate);
        Assert.All(Enum.GetValues<VsMode>(), mode => Assert.Equal(Vector2.One, Element(VsModeSelectScreen.RowElement(mode)).RenderTransform.Scale));

        _host.Step(1.0 / rate, Keys.Escape);
        Assert.InRange(Finish(rate), 0.534 - 1.0 / rate, 0.536 + 1.0 / rate);
        Assert.Equal(new[] { "open:ModeSelectReturn(row=versus)", "close" }, _host.Calls);
        Finish();
        Assert.True(IsShown(ModeSelectUiWriter.LightElement(ModeSelectUiWriter.VersusRow)));
    }

    [Fact]
    public void A_mode_leads_to_the_teams_and_cancel_comes_back_to_it()
    {
        OpenReady(VsModeSelectUiWriter.ScreenName);
        Tap(Keys.Down);
        Tap(Keys.Enter);
        Finish();
        Assert.Equal((VsMode.AiVsAi, VsTeamSelectUiWriter.ScreenName), (_host.Session.LastMode, _host.TopName));
        Finish();
        Tap(Keys.Escape);
        Finish();
        Assert.Equal(new[] { "open:VsTeamSelect", "close", "open:VsModeSelect(arrival=teams)", "close" }, _host.Calls);
        Assert.Single(_host.Desktop.Windows);

        // The background and the title are there already.
        _host.Step(0.01);
        Assert.Equal(1, Element(VsModeSelectUiWriter.BackgroundElement).Opacity);
        Assert.Equal(Vector2.One, Element(VsModeSelectUiWriter.TitleElement).RenderTransform.Scale);
        Finish();
        Assert.Equal(VsMode.AiVsAi, Lit);
    }

    // ---- The choice of the teams ----

    [Theory]
    [InlineData(VsMode.PlayerVsPlayer, "vs-plate-1p", "vs-plate-2p")]
    [InlineData(VsMode.PlayerVsAi, "vs-plate-1p", "vs-plate-com")]
    [InlineData(VsMode.AiVsAi, "vs-plate-com", "vs-plate-com")]
    public void Each_team_has_the_plate_of_who_directs_it(VsMode mode, string first, string second)
    {
        OpenTeams(mode);
        Assert.Equal((first, second), (Image(VsTeamSelectScreen.PlateElement(0)).SourceName, Image(VsTeamSelectScreen.PlateElement(1)).SourceName));
        for (int place = 0; place < 6; place++)
        {
            Assert.Equal("vs-place-empty", Image(VsTeamSelectScreen.PlaceElement(place)).SourceName);
            Assert.Equal(new Rectangle(96 + place % 3 * 48, 72 + place / 3 * 56, 48, 48), Element(VsTeamSelectScreen.PlaceElement(place)).LayoutBounds);
        }
    }

    [Fact]
    public void A_player_fills_both_teams_and_sees_where_the_cursor_is()
    {
        OpenTeams(VsMode.PlayerVsAi);
        var dimmed = new Color(128, 128, 128);
        Color? Tint(string name) => Image(name).TextureColor;
        Assert.Equal((Color.White, dimmed), (Tint(VsTeamSelectScreen.PanelElement(0)), Tint(VsTeamSelectScreen.PanelElement(1))));
        Assert.Equal((Color.White, dimmed), (Tint(VsTeamSelectScreen.PlaceElement(0)), Tint(VsTeamSelectScreen.PlaceElement(1))));

        Tap(1, Buttons.DPadDown);
        Assert.Equal("vs-portrait-01", Image(VsTeamSelectScreen.PlaceElement(0)).SourceName);
        Tap(1, Buttons.DPadRight);
        Assert.Equal((dimmed, Color.White), (Tint(VsTeamSelectScreen.PlaceElement(0)), Tint(VsTeamSelectScreen.PlaceElement(1))));
        Tap(1, Buttons.DPadDown);
        Assert.Equal("vs-portrait-04", Image(VsTeamSelectScreen.PlaceElement(1)).SourceName);
        Tap(1, Buttons.DPadRight);
        Tap(1, Buttons.DPadRight);
        Assert.Equal(Color.White, Tint(VsTeamSelectScreen.DoneElement(0)));
        Tap(1, Buttons.B);
        Assert.Equal((dimmed, Color.White), (Tint(VsTeamSelectScreen.PanelElement(0)), Tint(VsTeamSelectScreen.PanelElement(1))));
        Assert.Equal((dimmed, Color.White), (Tint(VsTeamSelectScreen.DoneElement(0)), Tint(VsTeamSelectScreen.PlaceElement(3))));
    }

    [Theory]
    [InlineData(VsMode.PlayerVsPlayer, 1, BattleSide.Team2)]
    [InlineData(VsMode.PlayerVsPlayer, 2, BattleSide.Team1)]
    [InlineData(VsMode.PlayerVsPlayer, 0, BattleSide.Team1)]
    [InlineData(VsMode.PlayerVsAi, 1, BattleSide.Team1)]
    public void A_key_acts_for_one_player_only(VsMode mode, int pads, BattleSide expected)
    {
        _host.GamePads.Clear();
        _host.GamePads.UnionWith(Enumerable.Range(1, pads));
        OpenTeams(mode);
        Tap(Keys.Right);
        Assert.Equal((expected == BattleSide.Team1 ? 1 : 0, expected == BattleSide.Team2 ? 1 : 0),
            (Selection.CursorOf(BattleSide.Team1), Selection.CursorOf(BattleSide.Team2)));
    }

    // The host gives the keys to the actions by itself; the engine does not when a modal screen is open.
    [Fact]
    public void The_screen_lets_the_keyboard_reach_the_actions()
    {
        OpenTeams(VsMode.PlayerVsAi);
        Assert.False(_host.Top.IsModal);
    }

    [Fact]
    public void Both_players_choose_at_the_same_time()
    {
        _host.GamePads.Add(2);
        OpenTeams(VsMode.PlayerVsPlayer);
        _host.HeldButtons[1] = [Buttons.DPadRight];
        _host.HeldButtons[2] = [Buttons.DPadDown];
        _host.Step(0.01);
        Assert.Equal((1, 0, 1), (Selection.CursorOf(BattleSide.Team1), Selection.CursorOf(BattleSide.Team2), Selection.Places[3]));
    }

    [Fact]
    public void The_teams_are_kept_when_the_player_leaves_and_comes_back()
    {
        OpenTeams(VsMode.PlayerVsAi);
        Tap(1, Buttons.DPadDown);
        Tap(1, Buttons.A);
        Finish();
        Assert.Equal(VsModeSelectUiWriter.ScreenName, _host.TopName);
        Finish();
        Tap(Keys.Enter);
        Finish();
        Finish();
        Assert.Equal("vs-portrait-01", Image(VsTeamSelectScreen.PlaceElement(0)).SourceName);
        Assert.False(Selection.IsConfirmed(BattleSide.Team1));
    }

    private void ConfirmBothTeams()
    {
        for (int team = 0; team < 2; team++)
        {
            Tap(1, Buttons.DPadDown);
            for (int column = 0; column < 3; column++)
                Tap(1, Buttons.DPadRight);
            if (team == 0)
                Tap(1, Buttons.B);
        }
    }

    [Theory]
    [InlineData(VsMode.PlayerVsPlayer, 2)]
    [InlineData(VsMode.PlayerVsAi, 1)]
    [InlineData(VsMode.AiVsAi, 1)]
    public void A_team_of_one_fighter_at_any_place_leads_to_the_battle_in_every_mode(VsMode mode, int secondTeamPad)
    {
        _host.GamePads.Add(2);
        OpenTeams(mode);
        ChooseOneFighter(1, column: 2);
        Assert.Equal(TeamSelectionState.Choosing, Selection.State);
        ChooseOneFighter(secondTeamPad, column: 1);
        Assert.Equal(TeamSelectionState.Confirmed, Selection.State);
        int[] places = [.. Selection.Places];
        Assert.Equal((0, 0, 0, 0), (places[0], places[1], places[3], places[5]));
        Finish();
        _host.Step(0.01);

        BattleConfiguration battle = _host.Session.Configuration;
        Assert.Equal(BattleArenas.WorldPath(battle.Arena), Assert.Single(_host.Worlds));
        Assert.Equal((mode.ControllerOf(BattleSide.Team1), mode.ControllerOf(BattleSide.Team2)), (battle.Team1.Controller, battle.Team2.Controller));
        Assert.Equal([places[2]], battle.Team1.Fighters);
        Assert.Equal([places[4]], battle.Team2.Fighters);
        Assert.DoesNotContain(0, new[] { places[2], places[4] });
    }

    private void ChooseOneFighter(int pad, int column)
    {
        for (int i = 0; i < column; i++)
            Tap(pad, Buttons.DPadRight);
        Tap(pad, Buttons.DPadDown);
        for (int i = column; i < TeamSelection.ConfirmColumn; i++)
            Tap(pad, Buttons.DPadRight);
        Tap(pad, Buttons.B);
    }

    [Theory]
    [InlineData(VsMode.PlayerVsAi)]
    [InlineData(VsMode.AiVsAi)]
    public void The_second_gamepad_does_nothing_when_player_2_does_not_play(VsMode mode)
    {
        _host.GamePads.Add(2);
        OpenTeams(mode);
        Tap(2, Buttons.DPadDown);
        Tap(2, Buttons.DPadRight);
        Tap(2, Buttons.A);
        Assert.Equal((TeamSelectionState.Choosing, 0, 0), (Selection.State, Selection.CursorOf(BattleSide.Team1), Selection.CursorOf(BattleSide.Team2)));
        Assert.All(Selection.Places, fighter => Assert.Equal(TeamSelection.Empty, fighter));
    }

    // ---- The departure ----

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_departure_lasts_the_same_time_at_every_rate_and_asks_for_the_battle_once(int rate)
    {
        OpenTeams(VsMode.PlayerVsAi);
        ConfirmBothTeams();
        double start = _host.Time.TotalSeconds;
        _host.HeldButtons[1] = [Buttons.B];
        _host.Step(1.0 / rate);
        Assert.Equal(TeamSelectionState.Confirmed, Selection.State);
        _host.HeldButtons[1] = [Buttons.A];
        while (_host.Worlds.Count == 0 && _host.Time.TotalSeconds - start < 5)
            _host.Step(1.0 / rate);

        // One update to see the button, one to begin, one to see the end.
        Assert.InRange(_host.Time.TotalSeconds - start, 148 * Picture, 148 * Picture + 3.0 / rate + 0.001);
        for (int i = 0; i < rate; i++)
            _host.Step(1.0 / rate);
        Assert.Equal(BattleArenas.WorldPath(_host.Session.Configuration.Arena), Assert.Single(_host.Worlds));
        Assert.Equal([1], _host.Session.Configuration.Team1.Fighters);
        Assert.Equal([4], _host.Session.Configuration.Team2.Fighters);
        Assert.Empty(_host.Calls);

        (double time, float seconds) = Assert.Single(_host.MusicFades);
        Assert.InRange(time - start, 53 * Picture, 53 * Picture + 4.0 / rate);
        Assert.Equal(95 * Picture, seconds, 0.001);
    }

    // FUN_8002cc04, a picture at a time.
    [Fact]
    public void The_balls_follow_the_game_until_one_covers_the_screen()
    {
        ModeSelectConstants table = ModeSelectConstants.Read(GameData.File(ConverterInputs.SelectExe));
        OpenTeams(VsMode.PlayerVsAi);
        ConfirmBothTeams();
        _host.HeldButtons[1] = [Buttons.B];
        _host.Step(0.001);
        _host.Step(0.00002);
        _host.Step(0.00002); // A little past the limit between two pictures.
        for (int picture = 0; picture < 148; picture++)
        {
            Assert.Equal(Math.Min(picture / 22.0, 1), Element(VsTeamSelectUiWriter.StartElement).RenderTransform.Scale.X, 0.02);
            for (int ball = 0; ball < 7; ball++)
            {
                string name = VsTeamSelectUiWriter.BallElement(ball + 1);
                int turn = picture - 23, late = picture - 56 - 8 * (ball - 1);
                bool isTurning = turn is >= 0 and < 30, isBursting = ball > 0 && late >= 0;
                Assert.True((isTurning || isBursting) == IsShown(name), $"{name} at the picture {picture}");
                if (isTurning)
                    IsAt(name, 50 * ball + 15 * turn, 260 - 8 * turn, (12288 - 350 * (turn + 1)) / 4096.0);
                else if (isBursting)
                    IsAt(name, 60 * (ball - 1), 20 + 12 * late, 1 + 400 * late / 4096.0);
            }

            Assert.Equal(picture >= 56 + 48, IsShown(VsTeamSelectUiWriter.CentreBallElement));
            _host.Step(Picture);
        }

        Assert.Equal(22096 / 4096.0, Element(VsTeamSelectUiWriter.CentreBallElement).RenderTransform.Scale.X, 0.01);

        void IsAt(string name, int angle, int radius, double scale)
        {
            var place = new Vector2(-table.Sine(angle % 360) * radius / 4096f, table.Cosine(angle % 360) * radius / 4096f);
            Assert.Equal(place, Element(name).RenderTransform.Translation, new Near(0.7f));
            Assert.Equal(scale, Element(name).RenderTransform.Scale.X, 0.01);
        }
    }

    // ---- The result ----

    [Theory]
    [InlineData(VsMode.PlayerVsPlayer, BattleSide.Team1, "vs-result-1p")]
    [InlineData(VsMode.PlayerVsPlayer, BattleSide.Team2, "vs-result-2p")]
    [InlineData(VsMode.PlayerVsAi, BattleSide.Team1, "vs-result-1p")]
    [InlineData(VsMode.PlayerVsAi, BattleSide.Team2, "vs-result-com")]
    [InlineData(VsMode.AiVsAi, BattleSide.Team1, "vs-result-com")]
    [InlineData(VsMode.AiVsAi, BattleSide.Team2, "vs-result-com")]
    public void The_result_names_the_winner(VsMode mode, BattleSide winner, string expected)
    {
        _host.Session.SetResult(new BattleResult(winner, VsBattle.Create(mode, [1, 0, 0, 4, 0, 0], BattleDifficulty.Normal, new Random(1))));
        OpenReady(BattleResultUiWriter.ScreenName);
        string shown = Assert.Single(new[] { "vs-result-1p", "vs-result-2p", "vs-result-com" }, name => IsShown(BattleResultScreen.ElementOf(name)));
        Assert.Equal((expected, expected), (shown, Image(BattleResultScreen.ElementOf(shown)).SourceName));
        Assert.Equal(Vector2.Zero, Element(BattleResultUiWriter.WinElement).RenderTransform.Translation);
        Assert.Equal(1, Element(BattleResultUiWriter.BackgroundElement).Opacity);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_words_and_the_picture_come_in_the_time_of_the_game(int rate)
    {
        _host.Open(BattleResultUiWriter.ScreenName);
        _host.Step(0.00001);
        _host.Step(0.2);
        Assert.Equal(-64, Element(BattleResultScreen.WinnerElement).RenderTransform.Translation.Y, 0.1);
        Assert.Equal(64, Element(BattleResultUiWriter.WinElement).RenderTransform.Translation.Y, 0.1);
        Assert.False(IsShown(BattleResultUiWriter.ChoicesElement));
        Assert.InRange(0.2 + Finish(rate), 0.599, 0.601 + 1.0 / rate);
        Assert.True(IsShown(BattleResultUiWriter.ChoicesElement));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, GameWorlds.VsSelect)]
    [InlineData(2, GameWorlds.ModeSelect)]
    public void Each_way_to_go_on_leads_to_its_world(int row, string? world)
    {
        BattleConfiguration battle = VsBattle.Create(VsMode.PlayerVsAi, [1, 0, 0, 4, 0, 0], BattleDifficulty.Normal, new Random(1));
        _host.Session.SetResult(new BattleResult(BattleSide.Team1, battle));
        _host.Session.SetConfiguration(battle);
        OpenReady(BattleResultUiWriter.ScreenName);
        for (int i = 0; i < row; i++)
            Tap(Keys.Down);
        Tap(Keys.Enter);
        Tap(Keys.Enter);
        Assert.Equal(world ?? BattleArenas.WorldPath(battle.Arena), Assert.Single(_host.Worlds));
        Assert.Same(battle, _host.Session.Configuration);
    }

    [Fact]
    public void A_button_held_since_the_battle_chooses_nothing()
    {
        _host.Step(0.01, Keys.Enter);
        _host.Open(BattleResultUiWriter.ScreenName);
        for (int i = 0; i < 120; i++)
            _host.Step(0.01, Keys.Enter);
        Assert.Empty(_host.Worlds);
        _host.Step(0.01);
        Tap(Keys.Enter);
        Assert.Single(_host.Worlds);
    }

    // ---- The data ----

    [Theory]
    [InlineData(GameWorlds.VsSelect, VsTeamSelectUiWriter.ScreenName, "menu-music", null)]
    [InlineData(GameWorlds.ModeSelect, ModeSelectUiWriter.ReturnScreenName, "menu-music", "versus")]
    [InlineData(GameWorlds.BattleResult, BattleResultUiWriter.ScreenName, "result-music", null)]
    public void Each_world_opens_its_screen_with_its_music(string path, string screen, string music, string? row)
    {
        Dictionary<Guid, string> files = _host.Json("AssetInfos.json")["asset_infos"]!
            .ToDictionary(info => Guid.Parse((string)info["id"]!), info => (string)info["file_name"]!);
        Assert.Contains(path, files.Values);
        JObject document = _host.Json(path);
        var world = new World();
        world.Load(document);
        var cutscene = new CutsceneAsset();
        cutscene.Load(_host.Json(files[world.StartupCutsceneAssetId]));
        Assert.Empty(cutscene.Validate().Messages);
        var open = Assert.IsType<OpenScreenCutsceneActionData>(cutscene.RootAction);
        Assert.Equal((screen, row), (open.Target, open.Parameters.GetValueOrDefault("row")));

        var emitter = new SoundEmitterComponent();
        emitter.Load((JObject)document["entity_references"]![1]!["entity"]!["root_component"]!);
        Assert.Equal(Path.Combine(MenuMusicWriter.AudioDirectory, music + ".sound"), files[emitter.SoundAssetId]);
        Assert.True(emitter.PlayOnStart);
        var sound = new SoundAsset();
        sound.Load(_host.Json(files[emitter.SoundAssetId]));
        Assert.Equal(music == "menu-music", sound.IsLooped);
    }

    // The engine finds a screen by its name: another asset with that name would hide it.
    [Fact]
    public void No_asset_has_the_name_of_a_screen()
    {
        (string Name, string File)[] assets = _host.Json("AssetInfos.json")["asset_infos"]!
            .Select(info => ((string)info["name"]!, (string)info["file_name"]!)).ToArray();
        string[] screens = assets.Where(asset => asset.File.EndsWith(".uiscreen")).Select(asset => asset.Name).ToArray();
        Assert.Contains(BattleResultUiWriter.ScreenName, screens);
        Assert.All(screens, screen => Assert.Single(assets, asset => asset.Name == screen));
    }

    // The table at 0x800206CC.
    [Fact]
    public void The_roster_has_the_order_of_the_game_and_the_three_it_leaves_out()
    {
        FighterRoster roster = FighterRosterWriter.Roster(VsSelectConstants.Read(GameData.File(ConverterInputs.SelectExe)));
        int[] selectable =
        [
            1, 4, 14, 15, 9, 20, 25, 24, 22, 23, 21, 2, 26, 13, 10, 30, 31, 28, 29, 27, 5, 35, 36, 6, 8, 12, 37, 32, 18, 3, 7, 16, 33, 17, 34,
        ];
        Assert.Equal(selectable, roster.SelectableNumbers());
        Assert.Equal([.. selectable, 11, 19, 38], roster.Fighters.Select(fighter => fighter.Number));
        Assert.All(selectable, number => Assert.True(File.Exists(Path.Combine(_output, "Sprites", roster.PortraitOf(number) + ".sprite"))));
        Assert.Throws<KeyNotFoundException>(() => roster.PortraitOf(11));
    }

    private sealed class Near(float distance) : IEqualityComparer<Vector2>
    {
        public bool Equals(Vector2 x, Vector2 y) => Vector2.Distance(x, y) <= distance;

        public int GetHashCode(Vector2 value) => 0;
    }
}
