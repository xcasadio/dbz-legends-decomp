using DbzLegendsGame.Battle;

namespace DbzLegendsConverter;

/// <summary>One scene played off line, ready to be written.</summary>
/// <param name="Name">The name of its cutscene, which starts the names of its assets.</param>
public sealed record SuperSceneSource(int Number, string Name, SceneRecording Recording, IReadOnlyList<SceneLayer> Layers, SceneSpace Space)
{
    /// <summary>The scenes the project has. The others give their result without being shown.</summary>
    public static readonly IReadOnlyList<int> Written = [33];

    public static readonly string PaletteFile = Path.Combine("CHR_DATA", "CH_EF_P0.B");

    /// <exception cref="InvalidDataException">A file of the scene is not the expected one.</exception>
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

        int attacker = Enumerable.Range(1, SuperSceneConstants.CharacterCount).First(character => scenes.CharacterScenes[character - 1].Contains(number));
        // The scene is the same whatever the target: its commands never read who it is.
        var cast = new SceneCast(Actor(attacker), Actor(attacker == 1 ? 2 : 1), [], []);
        SceneRecording recording = new SceneEvaluator(PsxExecutable.Open(inputs.VsExePath), ReadFile(scene.File), scene.Name, cast).Run();
        var memory = new SceneVideoMemory();
        memory.LoadBattle(ReadFile(ConverterInputs.EffectPicture), ReadFile(PaletteFile));
        SceneSpace space = SceneSpace.Of(recording);
        return new SuperSceneSource(number, SuperSceneRoles.CutsceneName(number), recording, SceneLayers.Build(recording, memory, space), space);
    }
}
