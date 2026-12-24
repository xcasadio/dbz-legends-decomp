using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Effects;
using CasaEngine.Framework.Particles.Authoring;
using CasaEngine.Framework.Particles;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the battle effects under <see cref="EngineEnvironment.ProjectPath"/>. A short effect is one particle that plays a
/// sheet, in a visual effect; an effect that is held or that flies is a sprite animation. The catalog is not saved here: the
/// project writer saves it once.
/// </summary>
public static class BattleEffectWriter
{
    public const string Directory = "Effects";

    /// <summary>The set of the ki blast, by angle of the camera.</summary>
    public const string Blast = "ki-blast";

    /// <summary>The game draws an effect one place nearer in its depth table, whose places are 4 units apart (UpdateHitEffectTask
    /// @ 0x800436D0, DrawSpriteGroup @ 0x80052DB4).</summary>
    public const float CameraOffset = 4;

    /// <summary>Ends the name of the animation that leads to a held effect.</summary>
    public const string StartSuffix = "-start";

    // The game has 5 views from the front to the back; the side one covers an eighth of a turn on each side.
    private const int ViewAngle = 45, LeftSideAngle = 90, RightSideAngle = 270;

    /// <summary>The visual effects: their name, the effect of the game, and whether it is mirrored.</summary>
    public static readonly IReadOnlyList<(string Name, string Effect, bool IsMirrored)> ShortEffects =
        BattleEffect.Definitions.Where(definition => definition.Loop.Length == 0).SelectMany(definition => definition.Name switch
        {
            // Drawn towards the right of the screen, or for a fighter that goes to the right.
            BattleEffect.HeavyHit or BattleEffect.SideDust =>
                new[] { (definition.Name + "-right", definition.Name, false), (definition.Name + "-left", definition.Name, true) },
            _ => [(definition.Name, definition.Name, false)],
        }).ToArray();

    /// <summary>The picture of an effect; the effect itself has the plain name, and the catalog finds an asset by its name.</summary>
    public static string SheetName(string effect) => effect + "-sheet";

    public static string PathOf(string name, string extension) => Path.Combine(Directory, name + extension);

    /// <param name="unitsPerPixel">The scale of the effects in the world.</param>
    /// <param name="blastSteps">How long a ki blast flies.</param>
    /// <param name="cameraOffset">How much nearer to the camera an effect is drawn.</param>
    /// <returns>The ids of the visual effects, by name.</returns>
    public static IReadOnlyDictionary<string, Guid> Write(IReadOnlyList<BattleEffect> effects, EffectPictures pictures, float unitsPerPixel, int blastSteps, double stepsPerSecond, float cameraOffset)
    {
        ArgumentNullException.ThrowIfNull(effects);
        System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, Directory));
        var ids = new Dictionary<string, Guid>();
        foreach (IGrouping<string, (string Name, string Effect, bool IsMirrored)> uses in ShortEffects.GroupBy(use => use.Effect))
        {
            BattleEffect effect = effects.Single(effect => effect.Name == uses.Key);
            BattleEffectSheet sheet = BattleEffectSheet.Build(effect, pictures, effect.Definition.Pictures);
            Guid texture = TitleScreenAssetWriter.WriteTexture(sheet.Premultiplied(), SheetName(effect.Name), Directory);
            foreach ((string name, _, bool isMirrored) in uses)
                ids.Add(name, WriteShortEffect(name, sheet, texture, isMirrored, unitsPerPixel, stepsPerSecond, cameraOffset));
        }

        foreach (BattleEffect effect in effects.Where(effect => effect.Definition.Loop.Length > 0))
            WriteSprites(effect, pictures, blastSteps, stepsPerSecond);
        WriteBlastSet();
        return ids;
    }

    private static Guid WriteShortEffect(string name, BattleEffectSheet sheet, Guid texture, bool isMirrored, float unitsPerPixel, double stepsPerSecond, float cameraOffset)
    {
        float seconds = (float)(sheet.CellCount / stepsPerSecond);
        var emitter = new ParticleEmitterDefinition
        {
            Name = name,
            Duration = seconds,
            Looping = false,
            MaxParticles = 1,
            Emission = { RateOverTime = 0, Bursts = { new ParticleBurst { CountMin = 1, CountMax = 1 } } },
            Initial =
            {
                Lifetime = FloatRange.Constant(seconds),
                Speed = FloatRange.Constant(0),
                Rotation = FloatRange.Constant(0),
                AngularVelocity = FloatRange.Constant(0),
                Size = Vector2Range.Constant(new Vector2(sheet.CellWidth, sheet.CellHeight) * unitsPerPixel),
            },
            Flip = { XProbability = isMirrored ? 1 : 0 },
            Renderer =
            {
                TextureAssetId = texture,
                CameraOffset = cameraOffset,
                // The pixels stay sharp, as in the sprites.
                TextureFilter = ParticleTextureFilter.Point,
                Flipbook = { Columns = sheet.CellCount, FrameCount = sheet.CellCount, FramesPerSecond = (float)stepsPerSecond },
            },
        };
        var particles = new ParticleEffectAsset { Name = name + "-particles", Emitters = { emitter } };
        Save(particles, particles.Id, particles.Name, PathOf(name, ".particle"));

        var effect = new VisualEffectAsset
        {
            Name = name,
            DurationSeconds = seconds,
            Elements = { new VisualEffectParticlesElement { ParticleAssetId = particles.Id } },
        };
        Save(effect, effect.Id, name, PathOf(name, ".vfx"));
        return effect.Id;
    }

    /// <summary>One sprite per picture, whose origin is that of the effect. The flight of a blast is written whole; the pictures
    /// of a held effect are one animation that ends, if it has a start, then one that loops.</summary>
    private static void WriteSprites(BattleEffect effect, EffectPictures sources, int blastSteps, double stepsPerSecond)
    {
        BattleEffectDefinition definition = effect.Definition;
        int[] pictures = definition.Pictures.Concat(definition.Loop).Distinct().ToArray();
        BattleEffectSheet sheet = BattleEffectSheet.Build(effect, sources, pictures);
        Guid texture = TitleScreenAssetWriter.WriteTexture(sheet.Image, SheetName(effect.Name), Directory);
        var sprites = new Dictionary<int, Guid>();
        for (int cell = 0; cell < pictures.Length; cell++)
        {
            string name = $"{effect.Name}-image{pictures[cell]}";
            string path = PathOf(name, ".sprite");
            var sprite = new SpriteData(Ids.For("sprite:" + path))
            {
                Name = name,
                SpriteSheetAssetId = texture,
                PositionInTexture = new Rectangle(cell * sheet.CellWidth, 0, sheet.CellWidth, sheet.CellHeight),
                Origin = new Point(sheet.CellWidth / 2, sheet.CellHeight / 2),
            };
            Save(sprite, sprite.Id, name, path);
            sprites.Add(pictures[cell], sprite.Id);
        }

        if (effect.Name is BattleEffect.BlastFront or BattleEffect.BlastSide)
        {
            IEnumerable<int> flight = definition.Pictures.Concat(
                Enumerable.Range(0, blastSteps - definition.Pictures.Length).Select(step => definition.Loop[step % definition.Loop.Length]));
            WriteAnimation(effect.Name, AnimationType.Once, flight, sprites, stepsPerSecond);
            return;
        }

        if (definition.Pictures.Length > 0)
            WriteAnimation(effect.Name + StartSuffix, AnimationType.Once, definition.Pictures, sprites, stepsPerSecond);
        WriteAnimation(effect.Name, AnimationType.Loop, definition.Loop, sprites, stepsPerSecond);
    }

    private static void WriteAnimation(string name, AnimationType type, IEnumerable<int> steps, IReadOnlyDictionary<int, Guid> sprites, double stepsPerSecond)
    {
        const string body = "body";
        var track = new Animation2dTrackData { LaneId = body, Name = body, TargetPartId = body, Property = Animation2dTrackProperty.Sprite };
        foreach (int picture in steps)
            track.SpriteKeyframes.Add(new Animation2dGuidKeyframeData((float)(track.SpriteKeyframes.Count / stepsPerSecond), sprites[picture]));

        // The engine takes the time of the last key as the length: without this key the last picture would not stay.
        track.SpriteKeyframes.Add(new Animation2dGuidKeyframeData((float)(track.SpriteKeyframes.Count / stepsPerSecond), track.SpriteKeyframes[^1].Value));

        string path = PathOf(name, ".anim2d");
        var animation = new Animation2dData(AnimationId(name)) { Name = name, AnimationType = type };
        animation.Parts.Add(new Animation2dPartData { Id = body, Name = body, DefaultSpriteId = track.SpriteKeyframes[0].Value });
        animation.Tracks.Add(track);
        Save(animation, animation.Id, name, path);
    }

    /// <summary>The blast is round from the front and from the back, and long from the side, where the game draws it as it flies to
    /// the right.</summary>
    private static void WriteBlastSet()
    {
        string path = PathOf(Blast, ".directionalAnim2d");
        var set = new DirectionalAnimation2dData(BlastId) { Name = Blast };
        for (int angle = 0; angle < 360; angle += ViewAngle)
        {
            set.Directions.Add(new DirectionalAnimation2dDirection
            {
                AngleDegrees = angle,
                AnimationId = AnimationId(angle is LeftSideAngle or RightSideAngle ? BattleEffect.BlastSide : BattleEffect.BlastFront),
                FlipX = angle == LeftSideAngle,
            });
        }

        Save(set, set.Id, Blast, path);
    }

    public static Guid BlastId => Ids.For("directionalAnim2d:" + PathOf(Blast, ".directionalAnim2d"));

    public static Guid AnimationId(string name) => Ids.For("anim2d:" + PathOf(name, ".anim2d"));

    private static void Save(object asset, Guid id, string name, string relativePath)
    {
        EditorAssetWriterService.SaveAsset(relativePath, asset);
        EditorAssetCatalogService.Add(id, name, relativePath);
    }
}
