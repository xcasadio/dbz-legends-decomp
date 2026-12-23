using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Input;
using CasaEngine.Framework.Input;
using DbzLegendsConverter;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class GameInputWriterTests : IDisposable
{
    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-game-input-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;

    public GameInputWriterTests()
    {
        Directory.CreateDirectory(_output);
        EngineEnvironment.ProjectPath = _output;
        EditorAssetCatalogService.Clear();
    }

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        Directory.Delete(_output, recursive: true);
    }

    // docs/OPTIONS_AND_SAVE_STUDY.md, 2.3: the default action of each button, from top to bottom of the screen.
    private static readonly (Buttons Button, string Action)[] GameRows =
    {
        (Buttons.DPadUp, "chase"),
        (Buttons.DPadDown, "distance"),
        (Buttons.B, "close-attack"),
        (Buttons.X, "ranged-attack"),
        (Buttons.Y, "charge"),
        (Buttons.A, "guard"),
        (Buttons.LeftShoulder, "character-next"),
        (Buttons.LeftTrigger, "character-previous"),
        (Buttons.RightShoulder, "target-next"),
        (Buttons.RightTrigger, "target-previous"),
        (Buttons.Back, "change-view"),
    };

    [Fact]
    public void Each_action_is_on_the_button_the_game_gives_it()
    {
        GameInputWriter.Write(SelectExeConstants.Read(GameData.File(ConverterInputs.SelectExe)),
            BootExeConstants.Read(GameData.File(ConverterInputs.BootExe)), 0.2f);
        var mapping = new ButtonsMapping();
        mapping.Load(JObject.Parse(File.ReadAllText(Path.Combine(_output, GameInputWriter.RelativePath))));

        Assert.Equal(
            GameRows.Concat(new[] { (Buttons.DPadRight, "right"), (Buttons.DPadLeft, "left"), (Buttons.Start, "start") }),
            mapping.Buttons.Select(entry => (entry.KeyButton.GamePadButton, entry.Name)));
        // Each action also has a key of its own.
        Assert.All(mapping.Buttons, entry => Assert.Equal(InputDevices.Keyboard, entry.AlternativeKeyButton.InputDevice));
        Assert.Equal(mapping.Buttons.Count, mapping.Buttons.Select(entry => entry.AlternativeKeyButton.Key).Distinct().Count());

        Assert.Equal(
            [("dash-up", "chase"), ("dash-back", "distance"), ("dash-left", "left"), ("dash-right", "right")],
            mapping.Sequences.Select(sequence => (sequence.Name, Assert.Single(sequence.Steps).Action)));
        Assert.All(mapping.Sequences, sequence => Assert.Equal(InputSequenceStep.Repeat(sequence.Steps[0].Action, 2, 0.2f), sequence.Steps[0]));
    }
}
