using System.Runtime.InteropServices;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>
/// Plays the scenes of the game and compares them with the original in an emulator: <see cref="SceneReferences"/> holds what
/// its memory contained at some steps.
/// </summary>
public sealed class SceneEvaluatorTests
{
    private static readonly PsxExecutable Executable = PsxExecutable.Open(GameData.File(ConverterInputs.VsExe));
    private static readonly SuperSceneConstants Constants = SuperSceneConstants.Read(GameData.File(ConverterInputs.VsExe));
    private static readonly VsExeConstants Fighters = VsExeConstants.Read(GameData.File(ConverterInputs.VsExe));

    private static SceneActor Actor(int character) => new(character, File.ReadAllBytes(GameData.File(Fighters.FighterFiles[character - 1])));

    private static SceneEvaluator Evaluator(int scene, int attacker, int teammates = 0)
    {
        SuperSceneInfo info = Constants.Scenes[scene - 1];
        SceneActor[] others = Enumerable.Repeat(Actor(1), teammates).ToArray();
        return new SceneEvaluator(Executable, File.ReadAllBytes(GameData.File(info.File)), info.Name, new SceneCast(Actor(attacker), Actor(4), others, others));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(25, 25)]
    public void A_scene_ends_with_any_number_of_teammates(int scene, int attacker)
    {
        int steps = Evaluator(scene, attacker).Run().Steps.Count;
        for (int teammates = 1; teammates <= 2; teammates++)
        {
            SceneRecording recording = Evaluator(scene, attacker, teammates).Run();

            Assert.Equal(steps, recording.Steps.Count);
            Assert.Empty(recording.Warnings);
        }
    }

    // The game asks at each step whether a voice line is ready; the records hold the answers of the console.
    [Theory]
    [MemberData(nameof(SceneReferences.Scenes), MemberType = typeof(SceneReferences))]
    public void A_scene_goes_step_by_step_as_in_the_game(int scene, int attacker, int steps, int[] voiceAnswers)
    {
        SceneEvaluator evaluator = Evaluator(scene, attacker);
        var answers = new Queue<bool>(voiceAnswers.SelectMany(static (count, index) => Enumerable.Repeat(index % 2 == 1, count)));
        evaluator.IsVoiceReady = _ => answers.Dequeue();
        Dictionary<int, int[]> expected = SceneReferences.States.Where(state => state[0] == scene).ToDictionary(static state => state[1]);
        while (!evaluator.IsOver)
        {
            evaluator.Step();
            if (expected.Remove(evaluator.StepCount, out int[]? state))
                Assert.Equal(state[2..], State(evaluator));
        }

        Assert.Empty(expected);
        Assert.Empty(answers);
        Assert.Equal(steps, evaluator.StepCount);
    }

    // The records give 275 steps for the first scene. The second one never ends when its lines are over before they start.
    [Theory]
    [InlineData(1, 1, 275)]
    [InlineData(31, 35, 308)]
    public void A_scene_waits_for_the_end_of_its_voice_lines(int scene, int attacker, int steps)
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);
        BattleSoundConstants sounds = BattleSoundConstants.Read(inputs.VsExePath);
        SceneEvaluator evaluator = Evaluator(scene, attacker);
        evaluator.VoiceSteps = voice => (int)Math.Ceiling(BattleSoundSource.VoiceClipSeconds(inputs, sounds, voice) * 20);

        Assert.Equal(steps, evaluator.Run().Steps.Count);
    }

    /// <summary>The angles, the target and the distance of the camera on screen, then the places and the angles of the attacker and of the target.</summary>
    private static int[] State(SceneEvaluator evaluator)
    {
        ReadOnlySpan<byte> camera = evaluator.ScratchpadMemory, attacker = evaluator.ReadFighter(0), target = evaluator.ReadFighter(3);
        return
        [
            .. Shorts(camera[0x7C..]), .. MemoryMarshal.Cast<byte, int>(camera.Slice(0xB4, 16)),
            .. Shorts(attacker[0x114..]), .. Shorts(attacker[0x11C..]), .. Shorts(target[0x114..]), .. Shorts(target[0x11C..]),
        ];

        static int[] Shorts(ReadOnlySpan<byte> bytes) => [BitConverter.ToInt16(bytes), BitConverter.ToInt16(bytes[2..]), BitConverter.ToInt16(bytes[4..])];
    }

    // Thirteen scenes draw random numbers.
    [Fact]
    public void A_scene_is_the_same_each_time()
    {
        SceneRecording first = Evaluator(6, 6).Run(), second = Evaluator(6, 6).Run();

        Assert.Equal(first.Steps.Select(State), second.Steps.Select(State));

        static string State(SceneStep step) => string.Join('|', step.Draws.SelectMany(static draw => draw.Primitives));
    }
}
