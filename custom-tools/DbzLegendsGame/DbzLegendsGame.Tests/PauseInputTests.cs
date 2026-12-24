using System.Reflection;
using System.Runtime.CompilerServices;
using CasaEngine.Engine.Input;
using CasaEngine.Engine.Input.Providers;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.Rendering;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using CasaEngine.Framework.UI;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>What the battle reads of the keyboard and the gamepad around a modal screen, with the inputs of the engine.</summary>
public sealed class PauseInputTests
{
    [Fact]
    public void A_key_held_while_the_pause_closes_gives_no_attack()
    {
        using var inputs = new Inputs();
        Assert.Null(inputs.Frame());
        Assert.Equal(FighterAction.Strike, inputs.Frame(Keys.D));
        inputs.Frame();

        inputs.IsPaused = true;
        Assert.Null(inputs.Frame());
        Assert.Null(inputs.Frame(Keys.D));
        inputs.IsPaused = false;
        for (int i = 0; i < 10; i++)
            Assert.Null(inputs.Frame(Keys.D));

        // The next press is one again.
        Assert.Null(inputs.Frame());
        Assert.Equal(FighterAction.Strike, inputs.Frame(Keys.D));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_gamepad_button_that_closes_a_screen_is_no_press_for_the_battle(bool isPause)
    {
        using var inputs = new Inputs();
        inputs.Press(Buttons.Start);
        Assert.True(inputs.IsStartPressed);
        SetOpen(true);
        inputs.Press(Buttons.Start);
        inputs.Press();
        // The interface reads the press first and closes the screen in the same frame.
        SetOpen(false);
        for (int i = 0; i < 10; i++)
        {
            inputs.Press(Buttons.Start);
            Assert.False(inputs.IsStartPressed);
        }

        inputs.Press();
        inputs.Press(Buttons.Start);
        Assert.True(inputs.IsStartPressed);

        void SetOpen(bool isOpen)
        {
            if (isPause)
                inputs.IsPaused = isOpen;
            else
                inputs.IsScreenOpen = isOpen;
        }
    }

    [Fact]
    public void A_direction_held_while_the_pause_closes_acts_at_once()
    {
        using var inputs = new Inputs();
        inputs.IsPaused = true;
        inputs.Press();
        inputs.Press(Buttons.DPadUp);
        inputs.IsPaused = false;
        FlightOrders flight = inputs.Press(Buttons.DPadUp).Flight;
        Assert.Equal((true, false), (flight.Forward, flight.ForwardPressed));
    }

    [Fact]
    public void A_press_under_the_pause_is_not_the_first_of_two()
    {
        using var inputs = new Inputs();
        inputs.Press();
        inputs.Press(Buttons.DPadDown);
        inputs.Press();
        Assert.Equal(DashSide.Back, inputs.Press(Buttons.DPadDown).Flight.Dash);
        for (int i = 0; i < 60; i++)
            inputs.Press();

        inputs.IsPaused = true;
        inputs.Press(Buttons.DPadDown);
        inputs.Press();
        inputs.IsPaused = false;
        inputs.Press(Buttons.B);
        inputs.Press();
        Assert.Null(inputs.Press(Buttons.DPadDown).Flight.Dash);
    }

    /// <summary>The keyboard of a window, whose view can have a modal screen.</summary>
    private sealed class Inputs : IWindowInputSource, IGamePadStateProvider, IDisposable
    {
        private readonly GameTime _time = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        private readonly Screens _screens = new();
        private readonly InputComponent _component;
        private readonly BattlePad _pad;
        private KeyboardState _keyboard;
        private Buttons _held;

        public Inputs()
        {
            var game = (CasaEngineGame)RuntimeHelpers.GetUninitializedObject(typeof(CasaEngineGame));
            typeof(Game).GetField("_components", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, new GameComponentCollection());
            _component = new InputComponent(game);
            _component.SetProviders(null!, null!, this);
            var views = new ViewManager();
            _component.InputRouter = new InputRouter(views);
            _component.InputRouter.RegisterFallbackInput(this);
            var view = new RenderView(new World(), new PerspectiveCameraComponent(), new Surface()) { Host = new Host(), UIView = _screens };
            views.Add(view);
            _component.InputRouter.AssignPlayer(PlayerIndex.One, view.Id);
            _component.PlayerInputMappings.Load(() =>
            {
                var mapping = new ButtonsMapping { Name = "game" };
                foreach (string name in BattleActions.All.Concat(NamesOf(typeof(PlayerOrderSource))).Distinct().Where(name => name != PlayerOrderSource.DashBackSequence))
                {
                    KeyButton button = name switch
                    {
                        PlayerOrderSource.AttackAction => new KeyButton(Keys.D),
                        PlayerOrderSource.ForwardAction => new KeyButton(Buttons.DPadUp),
                        PlayerOrderSource.BackAction => new KeyButton(Buttons.DPadDown),
                        BattleActions.Start => new KeyButton(Buttons.Start),
                        _ => new KeyButton(),
                    };
                    mapping.Buttons.Add(new InputMapping { Name = name, KeyButton = button, AlternativeKeyButton = new KeyButton() });
                }

                mapping.Sequences.Add(new InputSequence(PlayerOrderSource.DashBackSequence,
                    [InputSequenceStep.Press(PlayerOrderSource.BackAction), InputSequenceStep.Press(PlayerOrderSource.BackAction, 0.5f)]));
                return mapping;
            });
            var controller = new PlayerController();
            var input = new PlayerInput(controller, _component);
            _pad = new BattlePad(input.IsActionPressed, input.IsActionJustPressed, () => Vector3.UnitX, controller);
        }

        public bool IsStartPressed => _pad.IsStartPressed;

        public bool IsScreenOpen { set => _screens.HasModalInput = value; }

        /// <summary>The screen of the pause, which also closes the input of the players.</summary>
        public bool IsPaused
        {
            set
            {
                IsScreenOpen = value;
                _pad.SetEnabled(!value);
            }
        }

        /// <summary>One frame, then the attack the fighter gets.</summary>
        public FighterAction? Frame(params Keys[] keys)
        {
            _keyboard = new KeyboardState(keys);
            return Step().Attack;
        }

        /// <summary>One frame with buttons of the gamepad held, then the orders the fighter gets.</summary>
        public FighterOrders Press(Buttons held = 0)
        {
            _held = held;
            return Step();
        }

        private FighterOrders Step()
        {
            _component.Update(_time);
            _pad.Orders.Sample();
            return _pad.Orders.Read(new FighterView { Self = Fighter(0), Opponent = Fighter(3) }, 1f / 60);
        }

        public WindowInputSnapshot GetSnapshot() => new(_keyboard, new MouseState());

        public GamePadState GetState(PlayerIndex playerIndex, GamePadDeadZone gamePadDeadZone)
            => playerIndex == PlayerIndex.One ? new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, _held) : GamePadState.Default;

        public void Dispose() => _component.Dispose();

        private static IEnumerable<string> NamesOf(Type type)
            => type.GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.IsLiteral).Select(field => field.GetRawConstantValue()).OfType<string>();

        private static FighterSnapshot Fighter(int seat) => new()
        {
            Seat = seat, Target = 3 - seat, Position = new Vector3(seat * 100, 0, 0), Ki = 16000, Health = 1600,
            Status = new FighterStatus(FighterAction.Stay, FighterCondition.Able, 0, false),
        };
    }

    private sealed class Surface : IRenderSurface
    {
        public bool IsBackBuffer => false;
        public Rectangle ViewportRect => new(0, 0, 960, 720);
        public RenderTarget2D? RenderTarget => null;
        public void Apply(GraphicsDevice graphicsDevice) { }
        public void Restore(GraphicsDevice graphicsDevice) { }
    }

    private sealed class Host : IViewHost, IViewScreenBoundsHost
    {
        public ViewId ViewId => ViewId.Empty;
        public int Width => 960;
        public int Height => 720;
        public bool IsVisible => true;
        public Rectangle ScreenBounds => new(0, 0, Width, Height);
        public event Action<IViewHost, int, int>? Resized { add { } remove { } }
        public event Action<IViewHost>? Closed { add { } remove { } }
        public void NotifyResized(int newWidth, int newHeight) { }
        public void Dispose() { }
    }

    private sealed class Screens : IUIViewRuntime
    {
        public bool IsPointerOverUI => false;
        public bool IsPointerCaptured => false;
        public bool IsKeyboardCaptured => false;
        public bool HasModalInput { get; set; }
        public UIViewInputState InputState => new(false, false, false, HasModalInput);
        public UIViewMetrics Metrics { get; private set; } = new(new Point(1, 1), new Point(1, 1), 1, Rectangle.Empty);
        public void Update(GameTime gameTime) { }
        public void Draw() { }
        public void UpdateMetrics(UIViewMetrics metrics) => Metrics = metrics;
        public void PushScreen(IUIScreen screen) { }
        public IUIScreen? PopScreen() => null;
        public void RemoveScreen(IUIScreen screen) { }
        public void Dispose() { }
    }
}
