using System.Reflection;
using System.Runtime.CompilerServices;
using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Input.Providers;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Input;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>
/// The whole way from the buttons of a gamepad to the orders of a fighter: the written mapping, the input of the engine and
/// the order source of the game, with simulated gamepads and no window.
/// </summary>
public sealed class GamePadOrdersTests : IDisposable
{
    private const float DoubleTapSeconds = 0.2f;

    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-gamepad-orders-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly Devices _devices = new();
    private readonly InputComponent _input;
    private readonly PlayerOrderSource _first, _second;

    public GamePadOrdersTests()
    {
        Directory.CreateDirectory(_output);
        EngineEnvironment.ProjectPath = _output;
        EditorAssetCatalogService.Clear();
        GameInputWriter.Write(SelectExeConstants.Read(GameData.File(ConverterInputs.SelectExe)),
            BootExeConstants.Read(GameData.File(ConverterInputs.BootExe)), DoubleTapSeconds, Buttons.B, Buttons.A);
        string file = File.ReadAllText(Path.Combine(_output, GameInputWriter.RelativePath));

        // The input only needs the list of components of the game.
        var game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
        FieldInfo components = typeof(Game).GetField("_components", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(nameof(Game), "_components");
        components.SetValue(game, new GameComponentCollection());
        _input = new InputComponent(game);
        _input.SetProviders(_devices, _devices, _devices);
        _input.PlayerInputMappings.Load(() =>
        {
            var mapping = new ButtonsMapping();
            mapping.Load(JObject.Parse(file));
            return mapping;
        });
        _first = Player(PlayerIndex.One);
        _second = Player(PlayerIndex.Two);
        Hold(0, 0.1, 60);
    }

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        Directory.Delete(_output, recursive: true);
    }

    private PlayerOrderSource Player(PlayerIndex index)
        => new(new PlayerInput(new PlayerController { Player = new LocalPlayer { ControllerId = index } }, _input));

    /// <summary>Holds buttons of the first gamepad, and returns the orders of the first player at each frame.</summary>
    private List<FighterOrders> Hold(Buttons buttons, double seconds, int rate)
    {
        var orders = new List<FighterOrders>();
        _devices.Held = buttons;
        for (int i = (int)Math.Round(seconds * rate); i > 0; i--)
        {
            _input.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1d / rate)));
            _first.Sample();
            _second.Sample();
            orders.Add(_first.Read(default, 1f / rate));
            Assert.Equal(FighterOrders.None, _second.Read(default, 1f / rate));
        }

        return orders;
    }

    [Fact]
    public void Each_button_gives_the_order_of_the_game()
    {
        var expected = new Dictionary<Buttons, FighterOrders>
        {
            [Buttons.DPadUp] = new() { Flight = new FlightOrders { Forward = true } },
            [Buttons.DPadDown] = new() { Flight = new FlightOrders { Back = true } },
            [Buttons.DPadLeft] = FighterOrders.None,
            [Buttons.DPadRight] = FighterOrders.None,
            [Buttons.Y] = new() { Flight = new FlightOrders { Power = true } },
            [Buttons.A] = new() { Guard = true },
            [Buttons.X] = new() { Shoot = true },
        };
        foreach ((Buttons button, FighterOrders order) in expected)
        {
            Assert.Equal(order, Hold(button, 0.1, 60)[^1]);
            Assert.Equal(FighterOrders.None, Hold(0, 0.5, 60)[^1]);
        }
    }

    [Fact]
    public void The_aura_buttons_give_a_press_to_one_frame()
    {
        Hold(Buttons.Y, 0.1, 60);
        List<FighterOrders> orders = Hold(Buttons.Y | Buttons.DPadUp, 0.1, 60);
        Assert.Equal(new FlightOrders { Power = true, Forward = true, ForwardPressed = true }, orders[0].Flight);
        Assert.All(orders.Skip(1), order => Assert.Equal(new FlightOrders { Power = true, Forward = true }, order.Flight));
    }

    [Theory]
    [InlineData(Buttons.DPadUp, DashSide.Up)]
    [InlineData(Buttons.DPadDown, DashSide.Back)]
    [InlineData(Buttons.DPadLeft, DashSide.Left)]
    [InlineData(Buttons.DPadRight, DashSide.Right)]
    public void Two_quick_presses_give_one_dash_at_any_frame_rate(Buttons direction, DashSide side)
    {
        foreach (int rate in new[] { 30, 60, 144 })
        {
            // The button of the ki stays held: it is what allows a dash without aura.
            List<DashSide> Dashes(double gap) => new[] { Hold(Buttons.Y | direction, 0.07, rate), Hold(Buttons.Y, gap, rate),
                    Hold(Buttons.Y | direction, 0.07, rate), Hold(Buttons.Y, 0.5, rate) }
                .SelectMany(part => part).Where(order => order.Flight.Dash is not null).Select(order => order.Flight.Dash!.Value).ToList();

            Assert.Equal([side], Dashes(0.07));
            Assert.Empty(Dashes(0.3));
        }
    }

    /// <summary>One gamepad, for the first player; a second one that nobody touches; no keyboard and no mouse.</summary>
    private sealed class Devices : IGamePadStateProvider, IKeyboardStateProvider, IMouseStateProvider
    {
        public Buttons Held { get; set; }

        public GamePadState GetState(PlayerIndex playerIndex, GamePadDeadZone gamePadDeadZone)
            => new(Vector2.Zero, Vector2.Zero, 0, 0, playerIndex == PlayerIndex.One ? Held : 0);

        KeyboardState IKeyboardStateProvider.GetState() => default;

        MouseState IMouseStateProvider.GetState() => default;
    }
}
