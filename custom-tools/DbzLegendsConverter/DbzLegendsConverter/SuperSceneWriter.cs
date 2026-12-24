using System.Globalization;
using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Effects;
using CasaEngine.Framework.Materials.Runtime;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Rendering.Models;
using CasaEngine.Framework.Rendering.ScreenEffects;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes a super attack scene as assets of the engine: a camera track, the tracks of the fighters, one visual effect and the
/// cutscene that plays them. Everything is dated in seconds. The catalog is not saved here: the project writer saves it once.
/// </summary>
public sealed class SuperSceneWriter
{
    public const string Directory = "SuperScenes";

    // A jump: the old value stays until this long before the new one, in seconds.
    private const double JumpSeconds = 0.001;

    // A camera track counts whole pictures: this many for each step of the game, so that a cut takes a tenth of a step.
    private const int PicturesPerStep = 10;

    // The volume register of a voice: a volume of a scene, from 0 to 127, is multiplied by the first and divided by the other.
    private const float VolumeUnit = 0x81 / (float)0x3FFF;

    // The volume at which the sounds of the battle are written (BattleSoundConstants.CueVolume).
    private const int BattleVolume = 0x40;

    private readonly SuperSceneSource _source;
    private readonly VsExeConstants _constants;
    private readonly IReadOnlyDictionary<string, Guid> _sounds;
    private readonly SuperSceneAnimations _animations;
    private readonly double _stepsPerSecond;

    private SuperSceneWriter(SuperSceneSource source, VsExeConstants constants, IReadOnlyDictionary<string, Guid> sounds, SuperSceneAnimations animations)
    {
        _source = source;
        _constants = constants;
        _sounds = sounds;
        _animations = animations;
        _stepsPerSecond = constants.FramesPerSecond;
    }

    /// <summary>The path of an asset, relative to the project.</summary>
    public static string PathOf(string name) => Path.Combine(Directory, name);

    public static string CameraName(string scene) => scene + "-camera";
    public static string EffectName(string scene) => scene + "-effect";

    /// <param name="sounds">The ids of the sound assets, by name.</param>
    public static void Write(IReadOnlyList<SuperSceneSource> sources, VsExeConstants constants, IReadOnlyDictionary<string, Guid> sounds, SuperSceneAnimations animations)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(sounds);
        ArgumentNullException.ThrowIfNull(animations);
        System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, Directory));
        foreach (SuperSceneSource source in sources)
            new SuperSceneWriter(source, constants, sounds, animations).Write();
    }

    private void Write()
    {
        Save(PathOf(CameraName(_source.Name)) + ".cameratrack", CameraName(_source.Name), Camera(_source, _constants));
        Guid effect = WriteEffect();
        var actions = new ParallelCutsceneActionData();
        actions.Actions.Add(new PlayCameraTrackCutsceneActionData
        {
            EntityName = BattleArenaCamera.EntityName, TrackName = CameraName(_source.Name), FollowName = "$" + SuperSceneRoles.Stage,
        });
        actions.Actions.Add(new PlayEffectCutsceneActionData { EffectAssetId = effect, EntityName = "$" + SuperSceneRoles.Stage });
        foreach ((int role, string name) in new[] { (SuperSceneSource.AttackerRole, SuperSceneRoles.Attacker), (SuperSceneSource.TargetRole, SuperSceneRoles.Target) })
        {
            string track = SuperSceneRoles.TrackName(_source.Number, name);
            Save(PathOf(track) + ".transformtrack", track, FighterTrack(role));
            actions.Actions.Add(new PlayTransformTrackCutsceneActionData
            {
                EntityName = "$" + name, TrackName = track, RelativeToName = "$" + SuperSceneRoles.Stage, Wait = PlayClipWait.None,
            });
            actions.Actions.AddRange(Animations(role, name));
            actions.Actions.AddRange(Tints(role, name));
        }

        actions.Actions.AddRange(Flashes());
        actions.Actions.AddRange(Sounds());
        actions.Actions.Add(At(_source.Recording.Steps.Count, new EventCutsceneActionData { Name = SuperSceneRoles.EndEvent }));
        // The last picture stays while the game fades it out.
        actions.Actions.Add(new WaitCutsceneActionData { Seconds = (float)Seconds(_source.Recording.Steps.Count + SceneSpace.FadeSteps) });

        var cutscene = new CutsceneAsset { Name = _source.Name, RootAction = actions };
        cutscene.Roles.AddRange([SuperSceneRoles.Stage, SuperSceneRoles.Attacker, SuperSceneRoles.Target]);
        CutsceneValidationResult validation = cutscene.Validate();
        if (!validation.IsValid)
            throw new InvalidOperationException($"Cutscene '{_source.Name}': {string.Join(" ", validation.Messages.Select(message => $"{message.Path}: {message.Message}"))}");
        SaveAsset(cutscene, cutscene.Id, _source.Name, ".cutscene");
    }

    private double Seconds(double step) => step / _stepsPerSecond;

    // ---- The camera ----

    /// <summary>The track of the camera, relative to the middle of the scene.</summary>
    public static JObject Camera(SuperSceneSource source, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(constants);
        // The angles are reduced with the place: a turn of the tolerance counts as much as a move of the other one.
        const double angleWeight = SceneKeys.PlaceTolerance / SceneKeys.AngleTolerance;
        // The camera may come from far away while the picture is still dark, from out of the arena: it waits where the fade ends.
        SceneCamera[] cameras = [.. source.Recording.Steps.Select((_, index) => source.Recording.Steps[Math.Max(index, SceneSpace.FadeSteps)].Camera)];
        IReadOnlyList<double[]> angles = SceneKeys.Unwrap(cameras.Select(camera => SceneSpace.CenteredOrientation(camera, constants).ToAngles()).ToArray());
        double[][] poses = cameras.Select((camera, index) =>
            (double[])[.. source.Space.Eye(camera).ToArray(), .. angles[index].Select(static angle => angle * angleWeight)]).ToArray();

        var keys = new JArray();
        float view = 2 * MathF.Atan(constants.DisplayHeight / 2f / constants.ProjectionDistance);
        (double Step, double[] Value, bool Holds)[] dated = [.. Dated(SceneKeys.Reduce(poses, SceneKeys.PlaceTolerance), 1.0 / PicturesPerStep)];
        // The camera of the fight takes the picture back once the track is over: it lasts until the picture is black.
        foreach ((double step, double[] pose, _) in dated.Append((poses.Length + 2 * SceneSpace.FadeSteps, dated[^1].Value, true)))
        {
            Quaternion turn = Turn(pose[3..].Select(static angle => angle / angleWeight).ToArray());
            keys.Add(new JObject
            {
                ["frame"] = (int)Math.Round(step * PicturesPerStep),
                ["position"] = Numbers(pose[..3]),
                ["rotation"] = Numbers([turn.X, turn.Y, turn.Z, turn.W]),
                ["field_of_view"] = view,
            });
        }

        const int unit = 100000;
        return new JObject
        {
            ["frame_rate"] = new JObject { ["numerator"] = (int)Math.Round(constants.FramesPerSecond * PicturesPerStep * unit), ["denominator"] = unit },
            ["interpolation"] = "linear",
            ["keys"] = keys,
        };
    }

    /// <summary>Angles in 4096ths of a turn, turned around z, then x, then y.</summary>
    private static Quaternion Turn(double[] angles)
        => Quaternion.CreateFromYawPitchRoll((float)(angles[1] * Math.Tau / 4096), (float)(angles[0] * Math.Tau / 4096), (float)(angles[2] * Math.Tau / 4096));

    /// <summary>The dates of keys between which the engine goes straight: a value that is held has a key at its two ends.</summary>
    private static IEnumerable<(double Step, double[] Value, bool Holds)> Dated(IReadOnlyList<SceneKey> keys, double jump)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            yield return (keys[i].Step, keys[i].Value, keys[i].Holds);
            if (keys[i].Holds && i + 1 < keys.Count)
                yield return (keys[i + 1].Step - jump, keys[i].Value, true);
        }
    }

    private static JArray Numbers(IEnumerable<double> values) => new(values.Select(static value => (object)(float)value));

    // ---- The fighters ----

    private IReadOnlyList<SceneFighterState> StatesOf(int role) => _source.Recording.Steps.Select(step => step.Fighters[role]
        ?? throw new InvalidOperationException($"'{_source.Name}': nobody plays the role {role}.")).ToArray();

    private JObject FighterTrack(int role)
    {
        IReadOnlyList<SceneFighterState> states = StatesOf(role);
        JArray Keys(IReadOnlyList<SceneKey> keys, Func<double[], IEnumerable<double>> value) => new(keys.Select(key =>
        {
            JArray result = Numbers(value(key.Value));
            result.AddFirst(Seconds(key.Step));
            if (key.Holds)
                result.Add("step");
            return (object)result;
        }));

        return new JObject
        {
            ["version"] = 1,
            ["position"] = new JObject
            {
                ["keys"] = Keys(SceneKeys.Reduce(states.Select(state => _source.Space.Place(state.Position).ToArray()).ToArray(), SceneKeys.PlaceTolerance), static value => value),
            },
            ["rotation"] = new JObject
            {
                // A fighter turns around y only: its picture stays upright.
                ["keys"] = Keys(SceneKeys.Reduce(SceneKeys.Unwrap(states.Select(static state => new double[] { -state.Angles.Y }).ToArray()), SceneKeys.AngleTolerance), static value =>
                {
                    Quaternion turn = Turn([0, value[0], 0]);
                    return [turn.X, turn.Y, turn.Z, turn.W];
                }),
            },
        };
    }

    /// <summary>The game shows the animation: the scene does not know the character of a role.</summary>
    private IEnumerable<CutsceneActionData> Animations(int role, string name) => _animations.CuesOf(_source.Number, role)
        .Select(cue => At(cue.Step, new EventCutsceneActionData { Name = SuperSceneRoles.AnimationEvent(name), Payload = cue.Animation }));

    private IEnumerable<CutsceneActionData> Tints(int role, string name)
    {
        IReadOnlyList<SceneKey> keys = SceneKeys.Reduce(StatesOf(role).Select(static state => new double[] { state.Red, state.Green, state.Blue }).ToArray(), SceneKeys.ColorTolerance);
        yield return Tint(0, keys[0].Value, 0);
        for (int i = 1; i < keys.Count; i++)
        {
            // A colour that moves is asked at the key before, for the time between the two.
            yield return keys[i - 1].Holds
                ? Tint(keys[i].Step, keys[i].Value, 0)
                : Tint(keys[i - 1].Step, keys[i].Value, keys[i].Step - keys[i - 1].Step);
        }

        // 128 shows the picture with its own colours. The engine cannot make a sprite brighter than that.
        CutsceneActionData Tint(int step, double[] color, int steps) => At(step, new TintSpriteCutsceneActionData
        {
            EntityName = "$" + name,
            Color = new Color((int)Math.Min(255, color[0] * 255 / 128), (int)Math.Min(255, color[1] * 255 / 128), (int)Math.Min(255, color[2] * 255 / 128)),
            Duration = (float)Seconds(steps),
        });
    }

    private AtCutsceneActionData At(int step, params CutsceneActionData[] actions)
    {
        var at = new AtCutsceneActionData { Seconds = (float)Seconds(step) };
        at.Actions.AddRange(actions);
        return at;
    }

    // ---- The colours over the whole picture ----

    private IEnumerable<CutsceneActionData> Flashes()
    {
        foreach (SceneFlash flash in _source.Shapes.Flashes)
        {
            IReadOnlyList<SceneKey> keys = flash.Colors;
            for (int i = 0; i < keys.Count; i++)
            {
                bool moves = i + 1 < keys.Count && !keys[i].Holds;
                yield return Fade(keys[i].Step, keys[i].Value, moves ? keys[i + 1].Value : keys[i].Value, moves ? keys[i + 1].Step - keys[i].Step : 0);
            }

            yield return Fade(flash.EndStep, [0, 0, 0, 0], [0, 0, 0, 0], 0);

            AtCutsceneActionData Fade(int step, double[] from, double[] to, int steps) => At(step, new FadeScreenCutsceneActionData
            {
                From = Color(from), To = Color(to), DurationSeconds = (float)Seconds(steps), Layer = ScreenEffectLayer.AboveUI,
                BlendMode = flash.Blend switch
                {
                    SceneBlend.Additive => SpriteBlendMode.Additive,
                    SceneBlend.Subtractive => SpriteBlendMode.Subtractive,
                    _ => SpriteBlendMode.AlphaBlend,
                },
            });
        }

        static Color Color(double[] value) => new((byte)Math.Round(value[0]), (byte)Math.Round(value[1]), (byte)Math.Round(value[2]), (byte)Math.Round(value[3]));
    }

    // ---- The sounds ----

    private IEnumerable<CutsceneActionData> Sounds()
    {
        // The volume of each channel, and what 1 of it is worth for the sound it plays.
        var volumes = new Dictionary<int, (int Volume, float Unit)>();
        for (int step = 0; step < _source.Recording.Steps.Count; step++)
        {
            foreach (SceneSoundEvent sound in _source.Recording.Steps[step].Sounds)
            {
                string? channel = sound.Channel == 0 ? null : $"channel-{sound.Channel}";
                switch (sound.Kind)
                {
                    case SceneSoundKind.Scene or SceneSoundKind.Battle:
                        // A channel plays one sound at a time.
                        if (channel != null && volumes.Remove(sound.Channel))
                            yield return At(step, new StopSoundCutsceneActionData { Name = channel });
                        if (sound.Sound == 0)
                            break;
                        // PlaySoundEffect @ 0x8005FD9C: the sound of a battle is written at the volume of the battles.
                        bool isBattle = sound.Kind == SceneSoundKind.Battle;
                        float unit = isBattle ? 1f / BattleVolume : VolumeUnit;
                        if (channel != null)
                            volumes[sound.Channel] = (sound.Volume, unit);
                        yield return At(step, Play(isBattle ? $"battle-cue-{sound.Sound:D2}" : $"scene-{_source.Number:D2}-tone-{sound.Sound}", Math.Min(sound.Volume * unit, 1), channel));
                        break;
                    case SceneSoundKind.Cue:
                        yield return At(step, Play($"battle-cue-{sound.Sound:D2}", 1, null));
                        break;
                    case SceneSoundKind.Volume:
                        if (!volumes.TryGetValue(sound.Channel, out (int Volume, float Unit) playing))
                            break;
                        volumes[sound.Channel] = playing with { Volume = sound.VolumeEnd };
                        yield return At(step, new FadeSoundCutsceneActionData
                        {
                            Name = channel,
                            TargetVolume = Math.Min((sound.VolumeStep == 0 ? sound.Volume : sound.VolumeEnd) * playing.Unit, 1),
                            DurationSeconds = sound.VolumeStep == 0 ? 0 : (float)Seconds(Math.Abs(sound.VolumeEnd - sound.Volume) / (double)Math.Abs(sound.VolumeStep)),
                        });
                        break;
                    case SceneSoundKind.VoicePlay:
                        yield return At(step, Play($"voice-clip-{sound.Sound:D4}", 1, null));
                        break;
                    case SceneSoundKind.FighterVoice:
                        // The game knows the voice of the fighter who plays the role.
                        yield return At(step, new EventCutsceneActionData
                        {
                            Name = SuperSceneRoles.ShoutEvent(sound.Channel == SuperSceneSource.AttackerRole ? SuperSceneRoles.Attacker : SuperSceneRoles.Target),
                            Payload = sound.Sound.ToString(CultureInfo.InvariantCulture),
                        });
                        break;
                    case SceneSoundKind.VoiceLoad:
                        // The engine loads by itself.
                        break;
                    default:
                        throw new NotSupportedException($"'{_source.Name}': a sound '{sound.Kind}' at the step {step}.");
                }
            }
        }
    }

    private PlaySoundCutsceneActionData Play(string sound, float volume, string? channel) => new()
    {
        SoundAssetId = _sounds.TryGetValue(sound, out Guid id) ? id : throw new InvalidDataException($"'{_source.Name}': there is no sound '{sound}'."),
        Volume = volume, Name = channel, Lifetime = CutsceneAudioLifetime.Cutscene,
    };

    // ---- The effect ----

    private Guid WriteEffect()
    {
        string name = EffectName(_source.Name);
        var effect = new VisualEffectAsset { Name = name, DurationSeconds = Seconds(_source.Recording.Steps.Count + SceneSpace.FadeSteps) };
        foreach (SceneLayer layer in _source.Layers)
        {
            var element = new VisualEffectMeshElement
            {
                Name = layer.Name,
                ModelAssetId = WriteModel(layer),
                Blend = layer.Blend switch
                {
                    SceneBlend.Additive => RiggedMaterialBlendMode.Additive,
                    SceneBlend.Subtractive => RiggedMaterialBlendMode.Subtractive,
                    _ => RiggedMaterialBlendMode.Alpha,
                },
                DoubleSided = true,
                StartSeconds = Seconds(layer.FirstStep),
                EndSeconds = Seconds(layer.EndStep),
            };
            Add(VisualEffectProperty.Position, layer.Position, static value => Vector(value, 1));
            Add(VisualEffectProperty.Rotation, layer.Angles, static value => Vector(value, 360f / SceneMath.Turn));
            Add(VisualEffectProperty.Scale, layer.Scale, static value => Vector(value, 1));
            AddTrack(VisualEffectProperty.Color, EffectTrackKind.Color, EffectTrackInterpolation.Linear, Dated(layer.Color, JumpSeconds * _stepsPerSecond),
                static value => new Vector4(Vector(value, 1 / 128f), 1));
            if (layer.CellCount > 1)
                AddTrack(VisualEffectProperty.UvOffset, EffectTrackKind.Vector2, EffectTrackInterpolation.Step, Own(layer.Cell),
                    value => new Vector4((float)(value[0] / layer.CellCount), 0, 0, 0));
            if (layer.Visible.Count > 1)
                AddTrack(VisualEffectProperty.Visible, EffectTrackKind.Boolean, EffectTrackInterpolation.Step, Own(layer.Visible),
                    static value => new Vector4((float)value[0], 0, 0, 0));
            effect.Elements.Add(element);

            void Add(VisualEffectProperty property, IReadOnlyList<SceneKey> keys, Func<double[], Vector3> vector)
                => AddTrack(property, EffectTrackKind.Vector3, EffectTrackInterpolation.Linear, Dated(keys, JumpSeconds * _stepsPerSecond), value => new Vector4(vector(value), 0));

            void AddTrack(VisualEffectProperty property, EffectTrackKind kind, EffectTrackInterpolation interpolation,
                IEnumerable<(double Step, double[] Value, bool)> keys, Func<double[], Vector4> value)
            {
                var track = new EffectTrack(kind, interpolation);
                foreach ((double step, double[] key, _) in keys)
                    track.AddKey(Seconds(step), value(key));
                element.Tracks.Add(new VisualEffectPropertyTrack(property, track));
            }

            static IEnumerable<(double, double[], bool)> Own(IReadOnlyList<SceneKey> keys) => keys.Select(static key => ((double)key.Step, key.Value, true));
        }

        VisualEffectValidationResult validation = effect.Validate();
        if (!validation.IsValid)
            throw new InvalidOperationException($"Effect '{name}': {string.Join(" ", validation.Errors.Select(static error => $"{error.Path}: {error.Message}"))}");
        SaveAsset(effect, effect.Id, name, ".vfx");
        return effect.Id;

        static Vector3 Vector(double[] value, float unit) => new Vector3((float)value[0], (float)value[1], (float)value[2]) * unit;
    }

    private Guid WriteModel(SceneLayer layer)
    {
        string name = $"{_source.Name}-element-{layer.Name}";
        var material = new MaterialAsset("unlit-texture")
        {
            Name = name + "-material",
            SamplerStateName = "PointClamp",
            BlendStateName = layer.Blend == SceneBlend.Additive ? "Additive" : "AlphaBlend",
        };
        material.SetPropertyValue("base_color_texture", MaterialValue.FromTextureId(TitleScreenAssetWriter.WriteTexture(layer.Picture, name + "-picture", Directory)));
        material.SetPropertyValue("disable_fog", MaterialValue.FromBoolean(true));
        SaveAsset(material, material.Id, material.Name, ".material");

        var vertices = new List<VertexPositionNormalTexture>();
        var colors = new List<Color>();
        var indices = new List<uint>();
        foreach (SceneFace face in layer.Faces)
        {
            uint first = (uint)vertices.Count;
            foreach (SceneCorner corner in face.Corners)
            {
                // No light: any normal is right.
                vertices.Add(new VertexPositionNormalTexture(new Vector3((float)corner.Place.X, (float)corner.Place.Y, (float)corner.Place.Z),
                    Vector3.UnitZ, new Vector2((float)corner.U, (float)corner.V)));
                colors.Add(new Color(corner.Red, corner.Green, corner.Blue));
            }

            indices.AddRange([first, first + 1, first + 2]);
            if (face.Corners.Count == 4)
                indices.AddRange([first + 2, first + 1, first + 3]);
        }

        var mesh = new StaticModelMesh { Name = name, MaterialAssetId = material.Id };
        mesh.SetData(vertices.ToArray(), indices.ToArray());
        mesh.SetColors(colors.ToArray());
        var model = new StaticModel { Name = name, RootNode = new StaticModelNode { Name = name, MeshIndex = 0 } };
        model.Meshes.Add(mesh);
        SaveAsset(model, model.Id, name, ".staticModel");
        return model.Id;
    }

    private static void SaveAsset(object asset, Guid id, string name, string extension)
    {
        string path = PathOf(name) + extension;
        EditorAssetWriterService.SaveAsset(path, asset);
        EditorAssetCatalogService.Add(id, name, path);
    }

    private static void Save(string path, string name, JObject document)
    {
        EditorAssetWriterService.SaveDocument(path, document);
        EditorAssetCatalogService.Add(Ids.For("track:" + path), name, path);
    }
}
