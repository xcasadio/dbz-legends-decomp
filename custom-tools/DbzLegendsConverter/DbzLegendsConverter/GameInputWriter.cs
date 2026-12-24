using CasaEngine.EditorServices;
using CasaEngine.Engine.Input;
using CasaEngine.Framework.Input;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Menus;
using Microsoft.Xna.Framework.Input;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the actions of a fight and the gamepad buttons they start on (<c>.buttonsMapping</c>). The engine gives each player
/// a copy, on the gamepad of that player, and the button screen changes the copy. The menus have a mapping of their own, except
/// the choice of the teams, where each player has a cursor (<see cref="MenuActions"/>).
/// </summary>
/// <remarks>
/// The game keeps 14 masks a player: the place is the button, the mask is the action (<see cref="BootExeConstants.ButtonMasks"/>).
/// At boot each place holds the mask of its own button. ButtonConfigScreen lets the player exchange 11 of them; Left, Right
/// and Start stay. The game has no keyboard: the keys are a choice of the port, as a second input of each action. Both players
/// read the same keyboard.
/// </remarks>
public static class GameInputWriter
{
    public const string AssetName = "game-input";
    public const string RelativePath = AssetName + ".buttonsMapping";

    // The bits of the pad word of the game (docs/tasks/SDK_PAD_INPUT.md), on the button at the same place of a gamepad.
    private static readonly IReadOnlyDictionary<int, Buttons> PadButtons = new Dictionary<int, Buttons>
    {
        [0x1] = Buttons.LeftTrigger,     // L2
        [0x2] = Buttons.RightTrigger,    // R2
        [0x4] = Buttons.LeftShoulder,    // L1
        [0x8] = Buttons.RightShoulder,   // R1
        [0x10] = Buttons.Y,              // Triangle
        [0x20] = Buttons.B,              // Circle
        [0x40] = Buttons.A,              // Cross
        [0x80] = Buttons.X,              // Square
        [0x100] = Buttons.Back,          // Select
        [0x800] = Buttons.Start,
        [0x1000] = Buttons.DPadUp,
        [0x2000] = Buttons.DPadRight,
        [0x4000] = Buttons.DPadDown,
        [0x8000] = Buttons.DPadLeft,
    };

    // By place on a QWERTY keyboard: the arrows for the cross, the letters around them for the other hand.
    private static readonly IReadOnlyDictionary<string, Keys> ActionKeys = new Dictionary<string, Keys>
    {
        ["chase"] = Keys.Up,
        ["distance"] = Keys.Down,
        ["left"] = Keys.Left,
        ["right"] = Keys.Right,
        ["charge"] = Keys.W,
        ["ranged-attack"] = Keys.A,
        ["guard"] = Keys.S,
        ["close-attack"] = Keys.D,
        ["character-next"] = Keys.Q,
        ["target-next"] = Keys.E,
        ["character-previous"] = Keys.D1,
        ["target-previous"] = Keys.D3,
        ["change-view"] = Keys.Tab,
        ["start"] = Keys.Enter,
    };

    private const string Up = PlayerOrderSource.ForwardAction, Down = PlayerOrderSource.BackAction,
        Left = PlayerOrderSource.LeftAction, Right = PlayerOrderSource.RightAction, Attack = PlayerOrderSource.AttackAction;

    // Two presses of a direction. They follow the action, so also the button a player chose for it.
    private static readonly (string Name, string Action)[] Dashes =
    [
        (PlayerOrderSource.DashUpSequence, "chase"), (PlayerOrderSource.DashBackSequence, "distance"),
        (PlayerOrderSource.DashLeftSequence, "left"), (PlayerOrderSource.DashRightSequence, "right"),
    ];

    // The places the button screen does not show.
    private static readonly (string Action, int Mask)[] FixedActions = { ("right", 0x2000), ("left", 0x8000), ("start", 0x800) };

    /// <summary>The rows of the button screen, from top to bottom: a button and the action it has at first.</summary>
    /// <exception cref="InvalidDataException">The two executables do not describe the same buttons.</exception>
    public static IReadOnlyList<(Buttons Button, string Action)> ReadRows(SelectExeConstants screen, BootExeConstants defaults)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(defaults);

        var rows = new List<(Buttons Button, string Action)>();
        foreach (int place in screen.ButtonOrder)
        {
            if (place < 0 || place >= defaults.ButtonMasks.Count)
                throw new InvalidDataException($"SELECT.EXE puts the button {place} in a row, but there are {defaults.ButtonMasks.Count}.");
            int mask = defaults.ButtonMasks[place];
            if (!screen.ActionRowByMask.TryGetValue(mask, out int action))
                throw new InvalidDataException($"SELECT.EXE has no action for the mask 0x{mask:X} that SLPS_003.55 gives to button {place}.");
            if (!PadButtons.TryGetValue(mask, out Buttons button))
                throw new InvalidDataException($"The mask 0x{mask:X} of the button {place} is not a button of the gamepad.");
            rows.Add((button, OptionsScreenSource.ActionNames[action]));
        }

        if (rows.Select(row => row.Action).Distinct().Count() != OptionsScreenSource.ActionNames.Count)
            throw new InvalidDataException("The rows of the button screen do not hold each action once.");

        foreach ((string action, int mask) in FixedActions)
        {
            if (!defaults.ButtonMasks.Contains(mask))
                throw new InvalidDataException($"SLPS_003.55 gives no button the mask 0x{mask:X} of '{action}'.");
        }

        return rows;
    }

    /// <param name="doubleTapSeconds">The longest time between the two presses of a dash.</param>
    /// <param name="stepsPerSecond">The steps of the game, which its other sequences count in.</param>
    /// <param name="submit">The button that confirms in the menus.</param>
    /// <param name="cancel">The button that goes back in the menus.</param>
    public static void Write(SelectExeConstants screen, BootExeConstants defaults, float doubleTapSeconds, double stepsPerSecond, Buttons submit, Buttons cancel)
    {
        var mapping = new ButtonsMapping { Name = AssetName };
        foreach ((Buttons button, string action) in ReadRows(screen, defaults))
            mapping.Buttons.Add(Entry(action, button));

        foreach ((string action, int mask) in FixedActions)
            mapping.Buttons.Add(Entry(action, PadButtons[mask]));

        foreach ((string action, KeyButton input) in MenuEntries(submit, cancel))
            mapping.Buttons.Add(Entry(action, input, new KeyButton()));

        foreach ((string name, string action) in Dashes)
            mapping.Sequences.Add(new InputSequence(name, [InputSequenceStep.Repeat(action, 2, doubleTapSeconds)]));

        mapping.Directions = new InputDirections(Up, Down, Left, Right);
        mapping.Sequences.AddRange(CombatSequences(stepsPerSecond));

        EditorAssetWriterService.SaveAsset(RelativePath, mapping);
        EditorAssetCatalogService.Add(mapping.Id, AssetName, RelativePath);
    }

    /// <summary>
    /// The sequences of the melee. The game keeps the presses of its last steps, the newest first, and looks for each press in
    /// the few ones before the next: that many steps are the longest time here. A direction and a button can come together.
    /// </summary>
    private static IEnumerable<InputSequence> CombatSequences(double stepsPerSecond)
    {
        float Steps(int count) => (float)(count / stepsPerSecond);
        InputSequenceStep Then(string action, int steps) => InputSequenceStep.Press(action, Steps(steps));
        InputSequence Sequence(string name, params InputSequenceStep[] steps) => new(name, steps);

        // MatchFaceButton1000Within3 @ 0x80047FB8, MatchFaceButton4000Within3 @ 0x8004808C, FUN_8004b4a4 @ 0x8004B4A4.
        yield return Sequence(PlayerOrderSource.AttackUpSequence, InputSequenceStep.Press(Up), Then(Attack, 3));
        yield return Sequence(PlayerOrderSource.AttackDownSequence, InputSequenceStep.Press(Down), Then(Attack, 3));
        yield return Sequence(PlayerOrderSource.AttackLeftSequence, InputSequenceStep.Press(Left), Then(Attack, 4));
        yield return Sequence(PlayerOrderSource.AttackRightSequence, InputSequenceStep.Press(Right), Then(Attack, 4));
        // MatchFacingFaceThenOppositeFace @ 0x80047E18.
        yield return Sequence(PlayerOrderSource.AttackLeftRightSequence, InputSequenceStep.Press(Left), Then(Right, 4), Then(Attack, 4));
        yield return Sequence(PlayerOrderSource.AttackRightLeftSequence, InputSequenceStep.Press(Right), Then(Left, 4), Then(Attack, 4));
        // MatchFacingFaceTwice @ 0x80048160.
        yield return Sequence(PlayerOrderSource.AttackLeftLeftSequence, InputSequenceStep.Repeat(Left, 2, Steps(4)), Then(Attack, 3));
        yield return Sequence(PlayerOrderSource.AttackRightRightSequence, InputSequenceStep.Repeat(Right, 2, Steps(4)), Then(Attack, 3));
        // MatchClockwiseFaceSweep @ 0x800487DC, MatchCounterClockwiseFaceSweep @ 0x800489FC: four eighths of a turn in 8 steps.
        yield return Sequence(PlayerOrderSource.AttackClockwiseSequence,
            InputSequenceStep.Rotate(InputRotationSense.Clockwise, 180, Steps(8)), Then(Attack, 3));
        yield return Sequence(PlayerOrderSource.AttackCounterclockwiseSequence,
            InputSequenceStep.Rotate(InputRotationSense.CounterClockwise, 180, Steps(8)), Then(Attack, 3));
        // FUN_8004b5ac @ 0x8004B5AC.
        yield return Sequence(PlayerOrderSource.AttackThreeTimesSequence, InputSequenceStep.Repeat(Attack, 3, Steps(10)));

        // MatchStateGatedRepeatedFace @ 0x80049008, FUN_8004d0fc @ 0x8004D0FC.
        foreach ((string direction, string escape, string counter) in new[]
        {
            (Up, PlayerOrderSource.EscapeUpSequence, PlayerOrderSource.CounterUpSequence),
            (Down, PlayerOrderSource.EscapeDownSequence, PlayerOrderSource.CounterDownSequence),
            (Left, PlayerOrderSource.EscapeLeftSequence, PlayerOrderSource.CounterLeftSequence),
            (Right, PlayerOrderSource.EscapeRightSequence, PlayerOrderSource.CounterRightSequence),
        })
        {
            yield return Sequence(escape, InputSequenceStep.Repeat(direction, 2, Steps(5)), Then(PlayerOrderSource.PowerAction, 5));
            yield return Sequence(counter, InputSequenceStep.Press(direction), Then(PlayerOrderSource.GuardAction, 5));
        }

        // FUN_8004c300 @ 0x8004C300: five presses in the 20 steps it keeps.
        yield return Sequence(PlayerOrderSource.CallAssistSequence, InputSequenceStep.Repeat(PlayerOrderSource.GuardAction, 5, Steps(20)));
    }

    // The keys are those of the other menus (ui-input).
    private static (string Action, KeyButton Input)[] MenuEntries(Buttons submit, Buttons cancel) =>
    [
        (MenuActions.Left, new KeyButton(Buttons.DPadLeft)),
        (MenuActions.Right, new KeyButton(Buttons.DPadRight)),
        (MenuActions.Up, new KeyButton(Buttons.DPadUp)),
        (MenuActions.Down, new KeyButton(Buttons.DPadDown)),
        (MenuActions.Confirm, new KeyButton(submit)),
        (MenuActions.Cancel, new KeyButton(cancel)),
        (MenuActions.KeyLeft, new KeyButton(Keys.Left)),
        (MenuActions.KeyRight, new KeyButton(Keys.Right)),
        (MenuActions.KeyUp, new KeyButton(Keys.Up)),
        (MenuActions.KeyDown, new KeyButton(Keys.Down)),
        (MenuActions.KeyConfirm, new KeyButton(Keys.Enter)),
        (MenuActions.KeyCancel, new KeyButton(Keys.Escape)),
    ];

    private static InputMapping Entry(string action, Buttons button) => Entry(action, new KeyButton(button), new KeyButton(ActionKeys[action]));

    private static InputMapping Entry(string action, KeyButton input, KeyButton key) => new()
    {
        Name = action,
        ButtonBehavior = ButtonBehaviors.DigitalInput,
        KeyButton = input,
        AlternativeKeyButton = key,
    };
}
