using DbzLegendsGame.Battle;

namespace DbzLegendsConverter;

/// <summary>One scene played off line, ready to be written.</summary>
/// <param name="Name">The name of its cutscene, which starts the names of its assets.</param>
/// <param name="Attackers">The characters who play it.</param>
public sealed record SuperSceneSource(int Number, string Name, IReadOnlyList<int> Attackers, SceneRecording Recording, SceneShapes Shapes, SceneSpace Space)
{
    /// <summary>The roles that every scene has.</summary>
    public const int AttackerRole = 0, TargetRole = 3;

    public IReadOnlyList<SceneLayer> Layers => Shapes.Layers;

    /// <summary>The scenes the project has: all those that a character alone can play.</summary>
    public static readonly IReadOnlyList<int> Written =
    [
        1, 2, 3, 4, 5, 6, 7, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25,
        26, 27, 28, 29, 30, 31, 33, 34, 35, 36, 37, 38, 39, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51,
    ];

    public static readonly string PaletteFile = Path.Combine("CHR_DATA", "CH_EF_P0.B");

    /// <exception cref="InvalidDataException">A file of the scene is not the expected one; the message names the files.</exception>
    /// <exception cref="NotSupportedException">The scene shows something the converter cannot write; the message says what.</exception>
    public static IReadOnlyList<SuperSceneSource> ReadAll(ConverterInputs inputs, VsExeConstants constants, SuperSceneConstants scenes)
        => Written.Select(number => Read(inputs, constants, scenes, number)).ToArray();

    public static SuperSceneSource Read(ConverterInputs inputs, VsExeConstants constants, SuperSceneConstants scenes, int number)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(scenes);
        SuperSceneInfo scene = scenes.Scenes[number - 1];
        byte[] ReadFile(string name) => File.ReadAllBytes(Path.Combine(inputs.InputDirectory, name));
        SceneActor Actor(int character) => new(character, ReadFile(constants.FighterFiles[character - 1]));

        int[] attackers = Enumerable.Range(1, SuperSceneConstants.CharacterCount).Where(character => scenes.ScenesOf(character).Contains(number)).ToArray();
        int attacker = attackers[0], target = attacker == 1 ? 2 : 1;
        // The scene is the same whatever the target: its commands never read who it is.
        var cast = new SceneCast(Actor(attacker), Actor(target), [], []);
        BattleSoundConstants sounds = BattleSoundConstants.Read(inputs.VsExePath);
        SceneRecording recording;
        try
        {
            recording = new SceneEvaluator(PsxExecutable.Open(inputs.VsExePath), ReadFile(scene.File), scene.Name, cast)
            {
                VoiceSteps = voice => (int)Math.Ceiling(BattleSoundSource.VoiceClipSeconds(inputs, sounds, voice) * constants.FramesPerSecond),
            }.Run();
        }
        catch (InvalidDataException exception)
        {
            // The scene runs on the files themselves: the evaluator does not know their names.
            throw new InvalidDataException(
                $"'{scene.File}', played with '{constants.FighterFiles[attacker - 1]}' and '{constants.FighterFiles[target - 1]}': {exception.Message}", exception);
        }

        var memory = new SceneVideoMemory();
        memory.LoadBattle(ReadFile(ConverterInputs.EffectPicture), ReadFile(PaletteFile));
        SceneSpace space = SceneSpace.Of(recording);
        return new SuperSceneSource(number, SuperSceneRoles.CutsceneName(number), attackers, recording, SceneLayers.Build(recording, memory, space, constants), space);
    }
}
