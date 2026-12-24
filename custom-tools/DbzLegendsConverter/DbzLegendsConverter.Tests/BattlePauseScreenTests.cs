using CasaEngine.Engine.Input;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.UI.MGUI;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>Plays the generated screen of the pause, with its class, on a headless desktop.</summary>
public sealed class BattlePauseScreenTests : IClassFixture<ConvertedProject>, IDisposable
{
    private readonly string _settings = Path.Combine(Path.GetTempPath(), $"dbz-pause-{Guid.NewGuid():N}");
    private readonly ScreenHost _host;
    private readonly MGWindow _window;

    public BattlePauseScreenTests(ConvertedProject project)
    {
        _host = new ScreenHost(project.Output, _settings);
        _window = _host.Window(_host.Open(BattlePauseScreen.ScreenName));
        _host.Step(0.01);
        _host.Step(0.01);
    }

    public void Dispose()
    {
        _host.Dispose();
        if (Directory.Exists(_settings))
            Directory.Delete(_settings, recursive: true);
    }

    private void Tap(Keys key)
    {
        _host.Step(0.01, key);
        _host.Step(0.01);
    }

    [Fact]
    public void The_picture_is_where_the_game_writes_it_and_the_battle_gets_no_input()
    {
        Assert.Equal(new Rectangle(0x78, 0x6C, 0x50, 0x18), _window.GetElementByName(BattlePauseUiWriter.PictureElement).LayoutBounds);
        Assert.True(_host.Top.BlocksViewsBelow);
    }

    // The desktop of the tests has no gamepad: the data say what START does.
    [Fact]
    public void Start_of_a_gamepad_goes_on_with_the_battle()
    {
        var screen = new UIScreenAsset();
        screen.Load(_host.Json(BattlePauseUiWriter.ScreenRelativePath));
        UIScreenInputCommandData command = Assert.Single(screen.InputCommands);
        Assert.Equal((TitleScreenUiWriter.PauseInputName, BattlePauseScreen.ResumeCommand), (command.Input, command.Command));

        var mapping = new ButtonsMapping();
        mapping.Load(_host.Json(TitleScreenUiWriter.InputMappingName + ".buttonsMapping"));
        InputMapping start = mapping.Buttons.Single(entry => entry.Name == command.Input);
        Assert.Equal((Buttons.Start, Keys.None), (start.KeyButton.GamePadButton, start.AlternativeKeyButton.Key));
    }

    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Escape)]
    public void The_keyboard_goes_on_with_the_battle(Keys key)
    {
        Tap(key);
        Assert.Equal(["resume", "close"], _host.Calls);
    }

    [Theory]
    [InlineData(1, null)]
    [InlineData(2, GameWorlds.VsSelect)]
    public void The_other_choices_leave_the_battle(int row, string? world)
    {
        BattleConfiguration battle = _host.Session.Configuration;
        for (int i = 0; i < row; i++)
            Tap(Keys.Down);
        Tap(Keys.Enter);
        Assert.Equal(world ?? BattleArenas.WorldPath(battle.Arena), Assert.Single(_host.Worlds));
        Assert.Same(battle, _host.Session.Configuration);
        Assert.Empty(_host.Calls);
    }
}
