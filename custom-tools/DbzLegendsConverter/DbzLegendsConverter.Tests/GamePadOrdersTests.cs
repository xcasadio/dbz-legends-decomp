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

using FighterView = DbzLegendsGame.Battle.Contracts.FighterView;

/// <summary>
/// The whole way from the buttons of a gamepad to the orders of a fighter: the written mapping, the input of the engine and
/// the order source of the game, with simulated gamepads and no window.
/// </summary>
public sealed class GamePadOrdersTests : IDisposable
{
    private const float DoubleTapSeconds = 0.2f;
    private const double StepsPerSecond = 59.826 / 3;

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
            BootExeConstants.Read(GameData.File(ConverterInputs.BootExe)), DoubleTapSeconds, StepsPerSecond, Buttons.B, Buttons.A);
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
    {
        var input = new PlayerInput(new PlayerController { Player = new LocalPlayer { ControllerId = index } }, _input);
        return new PlayerOrderSource(input.IsActionPressed, input.IsActionJustPressed, () => Vector3.UnitX);
    }

    /// <summary>Holds buttons of the first gamepad, and returns the orders of the first player at each frame.</summary>
    private List<FighterOrders> Hold(Buttons buttons, double seconds, int rate, FighterView view = default)
    {
        var orders = new List<FighterOrders>();
        _devices.Held = buttons;
        for (int i = (int)Math.Round(seconds * rate); i > 0; i--)
        {
            _input.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1d / rate)));
            _first.Sample();
            _second.Sample();
            orders.Add(_first.Read(view, 1f / rate));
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

    public static TheoryData<FighterAction, bool, Buttons[], FighterAction> Attacks()
    {
        const Buttons up = Buttons.DPadUp, down = Buttons.DPadDown, left = Buttons.DPadLeft, right = Buttons.DPadRight, attack = Buttons.B;
        var data = new TheoryData<FighterAction, bool, Buttons[], FighterAction>();
        foreach (bool isOnRight in new[] { true, false })
        {
            Buttons toward = isOnRight ? right : left, away = isOnRight ? left : right;
            data.Add(FighterAction.Stay, isOnRight, [attack], FighterAction.Strike);
            data.Add(FighterAction.Stay, isOnRight, [toward, 0, attack], FighterAction.Strike);
            data.Add(FighterAction.Stay, isOnRight, [up, attack], FighterAction.LaunchUp);
            data.Add(FighterAction.Stay, isOnRight, [up | attack], FighterAction.LaunchUp);
            data.Add(FighterAction.Stay, isOnRight, [down, attack], FighterAction.LaunchDown);
            data.Add(FighterAction.Stay, isOnRight, [away, toward, attack], FighterAction.LaunchForward);
            data.Add(FighterAction.Stay, isOnRight, [toward, away, attack], FighterAction.Strike);
            data.Add(FighterAction.Strike, isOnRight, [toward, 0, toward, attack], FighterAction.RushForward);
            data.Add(FighterAction.Strike, isOnRight, [up, up | right, right, down | right, down, attack], FighterAction.RushClockwise);
            data.Add(FighterAction.Strike, isOnRight, [up, up | left, left, down | left, down, attack], FighterAction.RushCounterclockwise);
            data.Add(FighterAction.LaunchUp, isOnRight, [up], FighterAction.Chase);
            data.Add(FighterAction.LaunchDown, isOnRight, [down], FighterAction.Chase);
            data.Add(FighterAction.LaunchForward, isOnRight, [toward], FighterAction.Chase);
            data.Add(FighterAction.RushForward, isOnRight, [up, attack], FighterAction.LaunchUp);
            data.Add(FighterAction.RushForward, isOnRight, [toward, attack], FighterAction.LaunchForward);
            data.Add(FighterAction.RushClockwise, isOnRight, [away, attack], FighterAction.LaunchForward);
            data.Add(FighterAction.Chase, isOnRight, [attack, 0, attack, 0, attack], FighterAction.RushForward);
            data.Add(FighterAction.Chase, isOnRight, [toward, attack], FighterAction.LaunchForward);
            data.Add(FighterAction.Chase, isOnRight, [down, attack], FighterAction.LaunchDown);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Attacks))]
    public void Each_sequence_gives_the_attack_of_the_game(FighterAction action, bool isOnRight, Buttons[] presses, FighterAction expected)
    {
        FighterView view = View(action, isOnRight);
        foreach (int rate in new[] { 30, 60, 144 })
        {
            // Each picture of the hand lasts two frames at the lowest rate.
            var orders = presses.SelectMany(held => Hold(held, 2 / 30.0, rate, view)).ToList();
            Assert.Equal(expected, orders.Last(order => order.Attack is not null).Attack);
            Hold(0, 1, rate, view);
        }
    }

    [Fact]
    public void A_launched_fighter_escapes_and_calls_and_a_free_one_does_not()
    {
        FighterView free = View(FighterAction.Stay, true), launched = free with { Self = free.Self with { Reaction = FighterReaction.LaunchedUp } };
        Buttons[] escape = [Buttons.DPadLeft, 0, Buttons.DPadLeft, Buttons.Y];
        List<FighterOrders> Play(Buttons[] presses, FighterView view)
        {
            List<FighterOrders> orders = presses.SelectMany(held => Hold(held, 0.05, 60, view)).ToList();
            Hold(0, 1.5, 60, view);
            return orders;
        }

        Assert.Equal(DashSide.Left, Assert.Single(Play(escape, launched), order => order.Escape).Flight.Dash);
        Assert.DoesNotContain(Play(escape, free), order => order.Escape);

        Buttons[] call = [Buttons.A, 0, Buttons.A, 0, Buttons.A, 0, Buttons.A, 0, Buttons.A];
        Assert.Single(Play(call, launched), order => order.CallAssist);
        Assert.DoesNotContain(Play(call, free), order => order.CallAssist);
    }

    [Theory]
    [InlineData(Buttons.DPadUp, FighterAction.LaunchUp)]
    [InlineData(Buttons.DPadDown, FighterAction.LaunchDown)]
    [InlineData(Buttons.DPadRight, FighterAction.LaunchForward)]
    [InlineData(Buttons.DPadLeft, null)]
    public void A_direction_then_the_guard_counters(Buttons direction, FighterAction? expected)
    {
        FighterView view = View(FighterAction.Stay, isOnRight: true);
        List<FighterOrders> orders = [.. Hold(direction, 0.05, 60, view), .. Hold(Buttons.A, 0.05, 60, view)];
        Assert.Equal(expected, orders.Select(order => order.Counter).FirstOrDefault(counter => counter is not null));
    }

    private static FighterView View(FighterAction action, bool isOnRight)
    {
        FighterSnapshot Fighter(int seat, float x, FighterAction does) => new()
        {
            Seat = seat, Position = new Vector3(x, 0, 0), Status = new FighterStatus(does, FighterCondition.Able, 0), Ki = 1000, Health = 1000, Target = 3 - seat,
        };
        return new FighterView { Self = Fighter(0, 0, action), Opponent = Fighter(3, isOnRight ? 100 : -100, FighterAction.Stay) };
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
