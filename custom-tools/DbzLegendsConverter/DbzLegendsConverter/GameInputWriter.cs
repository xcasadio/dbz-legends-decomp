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
    /// <param name="submit">The button that confirms in the menus.</param>
    /// <param name="cancel">The button that goes back in the menus.</param>
    public static void Write(SelectExeConstants screen, BootExeConstants defaults, float doubleTapSeconds, Buttons submit, Buttons cancel)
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

        EditorAssetWriterService.SaveAsset(RelativePath, mapping);
        EditorAssetCatalogService.Add(mapping.Id, AssetName, RelativePath);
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
