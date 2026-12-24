using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Effects;
using CasaEngine.Framework.Scene.Cameras;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.Transform;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>The scene 33, written alone in a project of its own.</summary>
public sealed class WrittenScene : IDisposable
{
    public const int Number = 33;

    private readonly string? _previousProjectPath = EngineEnvironment.ProjectPath;

    public WrittenScene()
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);
        Constants = VsExeConstants.Read(inputs.VsExePath);
        Source = SuperSceneSource.Read(inputs, Constants, SuperSceneConstants.Read(inputs.VsExePath), Number);
        Directory.CreateDirectory(Output);
        EngineEnvironment.ProjectPath = Output;
        EditorAssetCatalogService.Clear();
        SuperSceneWriter.Write([Source], Constants, SoundNames.ToDictionary(static name => name, static name => Ids.For(name)));
    }

    public static IReadOnlyList<string> SoundNames => ["scene-33-tone-1", "scene-33-tone-2", "scene-33-tone-3", "voice-clip-1624"];

    public string Output { get; } = Path.Combine(Path.GetTempPath(), $"dbz-scene-{Guid.NewGuid():N}");
    public VsExeConstants Constants { get; }
    public SuperSceneSource Source { get; }
    public SceneRecording Recording => Source.Recording;

    public string Text(string name) => File.ReadAllText(Path.Combine(Output, SuperSceneWriter.PathOf(name)));

    public double Seconds(double step) => step / Constants.FramesPerSecond;

    public void Dispose()
    {
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        Directory.Delete(Output, recursive: true);
    }
}

public sealed class SuperSceneAssetsTests(WrittenScene scene) : IClassFixture<WrittenScene>
{
    private static Vector3 Vector(ScenePlace place) => new((float)place.X, (float)place.Y, (float)place.Z);

    // The blast around the attacker, the ray, then one mesh per flame.
    [Fact]
    public void Each_element_is_one_mesh()
    {
        Assert.Equal(
            [("0-0", SceneBlend.Alpha, 50, 86), ("1-1", SceneBlend.Alpha, 112, 205), ("2-2-additive", SceneBlend.Additive, 112, 205), ("3-3", SceneBlend.Alpha, 113, 205),
                ("4-4", SceneBlend.Alpha, 121, 205), ("5-5", SceneBlend.Alpha, 129, 205), ("6-6", SceneBlend.Alpha, 137, 205)],
            scene.Source.Layers.Select(static layer => (layer.Name, layer.Blend, layer.FirstStep, layer.EndStep)).Order());
        Assert.Equal([4, 5, 5, 5, 5, 5], scene.Source.Layers.Where(static layer => layer.Blend == SceneBlend.Alpha).OrderBy(static layer => layer.Name).Select(static layer => layer.CellCount));
        Assert.All(scene.Source.Layers, static layer => Assert.Contains(layer.Picture.Rgba.Where(static (_, index) => index % 4 == 3), static alpha => alpha > 0));
    }

    [Fact]
    public void The_keys_give_the_places_of_the_game_at_each_step()
    {
        foreach (SceneLayer layer in scene.Source.Layers.Where(static layer => layer.Name != "0-0"))
        {
            int entry = int.Parse(layer.Name.Split('-')[0]);
            for (int step = layer.FirstStep; step < layer.EndStep; step++)
            {
                ScenePlacement placement = scene.Recording.Steps[step].Draws.Single(draw => draw.Entry == entry).Primitives[0].Placement!;
                double[] place = scene.Source.Space.Place(placement.Position).ToArray(), written = SceneKeys.Evaluate(layer.Position, step);
                Assert.All(place.Zip(written), static pair => Assert.InRange(pair.Second - pair.First, -0.51, 0.51));
                Assert.Equal(placement.Scale.X / 4096.0, SceneKeys.Evaluate(layer.Scale, step)[0], 1 / 200.0);
            }
        }
    }

    // An eye placed by hand: the camera of the step 18 looks at (-25883, 128, -26383) from 500, turned by 3072 and tilted by 160.
    [Fact]
    public void The_camera_goes_where_the_game_puts_it()
    {
        CameraTrackAsset track = CameraTrackAsset.Parse(scene.Text("super-scene-33-camera.cameratrack"), "camera");
        Assert.Equal(scene.Constants.FramesPerSecond * 10, (double)track.FrameRateNumerator / track.FrameRateDenominator, 1e-3);

        ScenePoint origin = scene.Source.Space.Origin;
        double pitch = 160 * Math.Tau / 4096;
        var expected = new Vector3((float)(-25883 - origin.X - 500 * Math.Cos(pitch)), (float)(128 + 500 * Math.Sin(pitch)), origin.Z + 26383);
        Assert.Equal(expected, Vector(scene.Source.Space.Eye(scene.Recording.Steps[18].Camera)), new Near(0.5f));

        // It waits there while the picture is dark.
        Assert.Equal(Pose(track, SceneSpace.FadeSteps * 10), Pose(track, 0));
        foreach (int step in Enumerable.Range(SceneSpace.FadeSteps, scene.Recording.Steps.Count - SceneSpace.FadeSteps))
        {
            CameraTrackPose pose = Pose(track, step * 10);
            Assert.Equal(Vector(scene.Source.Space.Eye(scene.Recording.Steps[step].Camera)), pose.Position, new Near(1));
            // It sees what it looks at in the middle of the screen, or as much lower as the game draws it.
            SceneCamera camera = scene.Recording.Steps[step].Camera;
            Vector3 seen = Vector3.Transform(Vector(scene.Source.Space.Focus(camera)) - pose.Position, Quaternion.Conjugate(pose.Rotation));
            Assert.Equal(0, seen.X / -seen.Z, 0.01f);
            Assert.Equal(-SceneSpace.PictureDrop(camera, scene.Constants), seen.Y / -seen.Z * scene.Constants.ProjectionDistance, 3.0);
        }
    }

    public static TheoryData<int> WrittenNumbers => new(SuperSceneSource.Written);

    // The cameras of the scenes go farther from the middle of the arena than the one of a fight.
    [Theory]
    [MemberData(nameof(WrittenNumbers))]
    public void No_sky_shows_between_the_ground_and_the_mountains(int number)
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);
        SuperSceneSource source = number == WrittenScene.Number
            ? scene.Source
            : SuperSceneSource.Read(inputs, scene.Constants, SuperSceneConstants.Read(inputs.VsExePath), number);
        CameraTrackAsset track = CameraTrackAsset.Parse(SuperSceneWriter.Camera(source, scene.Constants).ToString(), "camera");
        var stage = new BattleStageSettings { BackdropDistance = BattleArenaModels.BackdropDistance(scene.Constants), BackdropPairsPerTurn = 1, EntranceSeconds = 0, StartHealth = 0 };
        for (int step = 0; step < source.Recording.Steps.Count; step++)
        {
            CameraTrackPose pose = Pose(track, step * 10);
            var camera = new PerspectiveCameraComponent { LocalPosition = pose.Position, LocalOrientation = pose.Rotation, FieldOfView = pose.FieldOfView };
            var backdrop = new StaticModelComponent();
            ArenaScript.PlaceBackdrop(camera, backdrop, stage);
            Matrix view = Matrix.CreateFromQuaternion(pose.Rotation) * Matrix.CreateTranslation(pose.Position);
            Matrix panel = Matrix.CreateFromQuaternion(backdrop.LocalOrientation) * Matrix.CreateTranslation(backdrop.LocalPosition);
            // It fails where the ground or the mountains stop.
            foreach (float aspect in new[] { 4 / 3f, 16 / 9f, 21 / 9f })
            foreach (float x in new[] { -1f, 0, 1f })
                ArenaView.Column(camera, view, aspect, panel, x);
        }
    }

    private static CameraTrackPose Pose(CameraTrackAsset track, int frame)
    {
        Assert.True(track.TrySample(frame, out CameraTrackPose pose));
        return pose;
    }

    [Theory]
    [InlineData(SuperSceneRoles.Attacker, 0)]
    [InlineData(SuperSceneRoles.Target, 3)]
    public void The_fighters_stand_where_the_game_puts_them(string role, int number)
    {
        TransformTrackAsset track = TransformTrackAsset.Parse(scene.Text(SuperSceneRoles.TrackName(33, role) + ".transformtrack"), role);
        var cursor = new TransformTrackCursor();
        for (int step = 0; step < scene.Recording.Steps.Count; step++)
        {
            TransformTrackSample sample = track.Sample(scene.Seconds(step), ref cursor);
            SceneFighterState state = scene.Recording.Steps[step].Fighters[number]!;
            Assert.Equal(Vector(scene.Source.Space.Place(state.Position)), sample.Position, new Near(1));
            // The front of an entity is -Z; a fighter of the game looks at (sin, cos) on (x, z), whose z goes the other way.
            double angle = state.Angles.Y * Math.Tau / 4096;
            Assert.Equal(new Vector3((float)Math.Sin(angle), 0, (float)-Math.Cos(angle)), Vector3.Transform(-Vector3.UnitZ, sample.Rotation), new Near(0.01f));
        }
    }

    [Fact]
    public void The_fighters_show_the_pictures_of_the_game()
    {
        FighterMeleeAnimations.Definition[] definitions = [.. FighterMeleeAnimations.Definitions, .. SuperSceneAnimations.Definitions];
        int compared = 0;
        foreach (int role in new[] { 0, 3 })
        {
            int start = 0;
            for (int step = 0; step < scene.Recording.Steps.Count; step++)
            {
                SceneFighterState state = scene.Recording.Steps[step].Fighters[role]!;
                if (step > 0 && scene.Recording.Steps[step - 1].Fighters[role]!.Sequence != state.Sequence)
                    start = step;
                if (definitions.FirstOrDefault(definition => definition.Name == SuperSceneAnimations.NameOf(state.Sequence)) is not { } definition)
                    continue;
                int[] pictures = definition.Pictures.SelectMany(static picture => Enumerable.Repeat(picture.Number, picture.Steps)).ToArray();
                int index = definition.Loops ? (step - start) % pictures.Length : Math.Min(step - start, pictures.Length - 1);
                // The first picture of a sequence is one step shorter in a scene than in the fight.
                int next = Math.Min(index + 1, pictures.Length - 1);
                Assert.True(pictures[index] == state.Picture || (step - start < pictures.Length && pictures[next] == state.Picture), $"role {role}, step {step}: {definition.Name} shows {pictures[index]}, the game {state.Picture}");
                compared++;
            }
        }

        Assert.True(compared > 180, $"{compared} pictures compared");
    }

    [Fact]
    public void The_cutscene_and_its_effect_are_valid()
    {
        var cutscene = new CutsceneAsset();
        cutscene.Load(JObject.Parse(scene.Text("super-scene-33.cutscene")));
        Assert.True(cutscene.Validate().IsValid);
        Assert.Equal([SuperSceneRoles.Stage, SuperSceneRoles.Attacker, SuperSceneRoles.Target], cutscene.Roles);
        IReadOnlyList<CutsceneActionData> actions = ((ParallelCutsceneActionData)cutscene.RootAction).Actions;
        AtCutsceneActionData[] dated = actions.OfType<AtCutsceneActionData>().ToArray();
        Assert.Equal([50, 50, 111, 112],
            dated.Where(static at => at.Actions[0] is PlaySoundCutsceneActionData).Select(at => (int)Math.Round(at.Seconds * scene.Constants.FramesPerSecond)));
        // The second sound fades from 64 to 0 by 5 at each step.
        var fade = Assert.Single(dated.Select(static at => at.Actions[0]).OfType<FadeSoundCutsceneActionData>());
        Assert.Equal(0f, fade.TargetVolume);
        Assert.Equal(scene.Seconds(64 / 5.0), fade.DurationSeconds, 1e-4);
        Assert.Equal(scene.Seconds(258), dated.Single(static at => at.Actions[0] is EventCutsceneActionData { Name: SuperSceneRoles.EndEvent }).Seconds, 1e-3);

        var effect = new VisualEffectAsset();
        effect.Load(JObject.Parse(scene.Text("super-scene-33-effect.vfx")));
        Assert.True(effect.Validate().IsValid);
        Assert.Equal(7, effect.Elements.Count);
    }

    private sealed class Near(float distance) : IEqualityComparer<Vector3>
    {
        public bool Equals(Vector3 a, Vector3 b) => Vector3.Distance(a, b) <= distance;
        public int GetHashCode(Vector3 value) => 0;
    }
}
