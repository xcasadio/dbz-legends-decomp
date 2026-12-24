using CasaEngine.Framework.Scene.World;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Hud;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>Plays the battle of the trial on the generated screen, with its class, on a headless desktop.</summary>
public sealed class BattleHudScreenTests(ConvertedProject project) : IClassFixture<ConvertedProject>, IDisposable
{
    private const double Frame = 1 / 60.0;

    private readonly HudTrialMode _trial = new();
    private readonly string _settings = Path.Combine(Path.GetTempPath(), $"dbz-hud-{Guid.NewGuid():N}");
    private ScreenHost _host = null!;
    private MGWindow _window = null!;

    public void Dispose()
    {
        _host?.Dispose();
        if (Directory.Exists(_settings))
            Directory.Delete(_settings, recursive: true);
    }

    private void Open(int width = 320)
    {
        double rate = project.Constants.FramesPerSecond;
        BattleHudViewModel model = _trial.Begin(BattleRulesDataWriter.Rules(project.Hud.Constants, project.Flight.Constants, rate),
            BattleRulesDataWriter.HudSettings(project.Hud.Constants, rate));
        _host = new ScreenHost(project.Output, _settings, width) { Hud = model };
        _window = _host.Window(_host.Open(BattleHudScreen.ScreenName));
        _host.Step(0);
    }

    private void Play(double seconds)
    {
        for (int i = 0; i < (int)Math.Round(seconds / Frame); i++)
        {
            _trial.Advance((float)Frame);
            _host.Step(Frame);
        }
    }

    private MGElement Element(string name) => _window.GetElementByName(name);

    private MGImage Image(string name) => (MGImage)Element(name);

    /// <summary>Where an element is drawn, with the transforms of all its parents.</summary>
    private Vector4 Drawn(string name)
    {
        MGElement element = Element(name);
        Rectangle bounds = element.LayoutBounds;
        Vector2 first = bounds.Location.ToVector2(), last = first + bounds.Size.ToVector2();
        for (MGElement? current = element; current is not null && current != _window; current = current.Parent)
        {
            Matrix matrix = current.RenderTransform.ToMatrix(current.LayoutBounds);
            (first, last) = (Vector2.Transform(first, matrix), Vector2.Transform(last, matrix));
        }

        return new Vector4(first, last.X, last.Y);
    }

    private static void Near(Vector4 expected, Vector4 actual, float tolerance = 0.6f)
        => Assert.True((expected - actual).Length() <= tolerance, $"Expected {expected}, not {actual}.");

    [Fact]
    public void The_screen_leaves_the_inputs_to_the_battle()
    {
        var screen = new UIScreenAsset();
        screen.Load(project.Json(BattleHudUiWriter.ScreenRelativePath));

        Assert.Equal((BattleHudScreen.ScreenName, typeof(BattleHudScreen).FullName), (screen.Name, screen.ScreenClassName));
        Assert.True(screen.FillView);
        Assert.False(screen.IsModal);
        Assert.Empty(screen.DefaultFocus ?? "");
        Open();
        Assert.Null(_host.Desktop.FocusedKeyboardHandler);
        Assert.DoesNotContain("<Button", File.ReadAllText(Path.Combine(project.Output, Path.ChangeExtension(BattleHudUiWriter.ScreenRelativePath, ".xaml"))));
    }

    // The quads of 0x80057A7C and 0x80058120 for the panels at (10, 50), (10, 90) and (310, 50).
    [Fact]
    public void Everything_is_where_the_game_draws_it()
    {
        Open();
        // The panels start out of the screen.
        Assert.True(Drawn("panel1Body").Z < 0);
        Assert.True(Drawn("panel4Body").Z > 320);
        Play(0.8);

        Near(new(10, 38, 108, 62), Drawn("panel1Body"));
        Near(new(10, 14, 58, 62), Drawn("panel1Portrait"));
        Near(new(60, 41, 101, 48), Drawn("panel1Health"));
        // The target looks at the panel, so its right is on the left.
        Near(new(140, 30, 108, 62), Drawn("panel1Target"));
        Near(new(10, 80, 74, 98), Drawn("panel2Body"));
        Near(new(10, 67, 41, 98), Drawn("panel2Portrait"));
        Near(new(43, 83, 70, 88), Drawn("panel2Health"));
        Near(new(310, 38, 212, 62), Drawn("panel4Body"));
        Near(new(310, 14, 262, 62), Drawn("panel4Portrait"));
        Near(new(219, 41, 260, 48), Drawn("panel4Health"));
        Near(new(180, 30, 212, 62), Drawn("panel4Target"));
        Near(new(310, 120, 246, 138), Drawn("panel6Body"));
        Near(new(80, 194, 160, 226), Drawn("gaugeFrameLeft"));
        Near(new(160, 194, 240, 226), Drawn("gaugeFrameRight"));
        Near(new(96, 199, 224, 215), Drawn("gaugeBar"));
        // The limit is the right of the clip of team 1.
        Assert.Equal(160, Drawn("gaugeTeam1").Z, 0.1f);
        Assert.Equal("face-04-normal", Image("panel1Target").SourceName);
    }

    [Fact]
    public void A_wide_view_keeps_the_panels_at_its_edges_and_the_gauge_in_the_middle()
    {
        Open(426);
        Play(0.8);

        Near(new(10, 38, 108, 62), Drawn("panel1Body"));
        Near(new(416, 38, 318, 62), Drawn("panel4Body"));
        Near(new(133, 194, 213, 226), Drawn("gaugeFrameLeft"), 1.1f);
    }

    [Fact]
    public void A_chain_turns_the_panel_over_then_shows_its_length()
    {
        Open();
        // The second hit is at 1.3 s.
        Play(1.3);
        Play(0.2);
        Assert.InRange(Math.Abs(Drawn("panel1Body").W - Drawn("panel1Body").Y), 0, 3);
        Play(0.2 + 0.25 + 0.05);

        Assert.Equal((0f, 1f, 0f, 1f), (Element("panel1Health").Opacity, Element("panel1Connect").Opacity, Element("panel1Target").Opacity, Element("panel1Ki").Opacity));
        Near(new(51, 38, 108, 54), Drawn("panel1Connect"));
        string number = Element("panel1Number1").Opacity == 1 ? "panel1Number1" : "panel1Number2";
        Assert.Equal((0f, "hud-digit-2"), (Element(number + "Tens").Opacity, Image(number + "Units").SourceName));
        Near(new(108, 31, 132, 63), Drawn(number + "Units"));

        // The banner: 0.4 s to come, 0.1 s for its number.
        Assert.Equal((1f, "hud-digit-2"), (Element("record").Opacity, Image("recordUnits").SourceName));
        Near(new(16, 168, 32, 184), Drawn("recordLetter1"));

        // 12 hits at 3 s, then the end of the chain at 4.5 s.
        Play(1.6);
        string last = Assert.Single(new[] { "panel1Number1", "panel1Number2" }, name => Element(name).Opacity == 1);
        Assert.Equal(("hud-digit-1", "hud-digit-2"), (Image(last + "Tens").SourceName, Image(last + "Units").SourceName));
        Assert.Equal("hud-digit-1", Image("recordTens").SourceName);
        Play(2.0);
        Assert.Equal((1f, 0f, 1f), (Element("panel1Health").Opacity, Element("panel1Connect").Opacity, Element("panel1Target").Opacity));
    }

    [Fact]
    public void The_new_active_fighter_goes_to_the_top_and_grows()
    {
        Open();
        Play(5.9);
        Vector4 before = Drawn("panel2Body");
        Near(new(10, 80, 74, 98), before);
        Play(0.3);
        Vector4 middle = Drawn("panel2Body");
        Assert.InRange(middle.Y, 40, 78);
        Play(0.5);

        Near(new(10, 38, 108, 62), Drawn("panel2Body"));
        Near(new(10, 80, 74, 98), Drawn("panel1Body"));
    }

    [Fact]
    public void Everything_leaves_during_a_super_attack_and_comes_back()
    {
        Open();
        // The gauge is full at 10 s, the attack ends at 12 s.
        Play(11);
        Assert.All(Enumerable.Range(1, 3), panel => Assert.True(Drawn($"panel{panel}Body").Z < 0));
        Assert.All(Enumerable.Range(4, 3), panel => Assert.True(Drawn($"panel{panel}Body").Z > 320));
        Assert.True(Drawn("gaugeFrameLeft").Y > 240);
        Play(1.8);
        Near(new(80, 194, 160, 226), Drawn("gaugeFrameLeft"));
        Assert.Equal(3, Enumerable.Range(1, 3).Count(panel => Drawn($"panel{panel}Body").X >= 9));
    }

    [Fact]
    public void A_defeated_fighter_leaves_after_its_KO()
    {
        Open();
        Play(17);
        // Active since 7 s; it fell at 14 s and the K.-O. lasts 3.21 s.
        Near(new(310, 38, 212, 62), Drawn("panel6Body"));
        Assert.Equal(0, Element("panel6Health").RenderTransform.Scale.X);
        Play(1);
        Assert.True(Drawn("panel6Body").Z > 320);
        Near(new(310, 38, 212, 62), Drawn("panel4Body"));
    }

    [Fact]
    public void The_moves_of_the_display_do_not_lay_it_out_again()
    {
        Open();
        Play(0.5);
        int layouts = 0;
        foreach (MGElement element in _window.TraverseVisualTree())
            element.OnLayoutUpdated += (_, _) => layouts++;
        // Nothing happens but the scroll of the gauge, then a chain, its number and the banner.
        Play(0.4);
        Assert.Equal(0, layouts);
        Play(3);
        Assert.Equal(0, layouts);
    }

    [Fact]
    public void The_trial_world_opens_the_screen_over_an_arena()
    {
        var world = new World();
        world.Load(project.Json(HudTrialWriter.WorldPath));

        Assert.Equal(typeof(HudTrialScript).FullName, world.GameplayProxyClassName);
        Assert.Contains(BattleHudScreen.ScreenName, project.Json(project.Files[world.StartupCutsceneAssetId]).ToString());
        Assert.Equal(HudTrialWriter.WorldPath, (string?)project.Json(HudTrialWriter.Name + ".json")["FirstWorldLoaded"]);
    }

    [Fact]
    public void No_other_asset_has_the_name_of_the_screen()
    {
        Assert.Single(project.Json("AssetInfos.json")["asset_infos"]!, info => (string?)info["name"] == BattleHudScreen.ScreenName);
    }
}
