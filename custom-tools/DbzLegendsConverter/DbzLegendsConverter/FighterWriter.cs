using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Assets.Sprites;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the fighters under <see cref="EngineEnvironment.ProjectPath"/>, with the engine's own writers: one folder per
/// archive, named with its file code. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class FighterWriter
{
    public const string Directory = "Fighters";

    /// <summary>A path without its extension, relative to the project.</summary>
    public static string PathOf(string code, string name) => Path.Combine(Directory, code, name);

    /// <summary>The numbers are those of the archive.</summary>
    public static string SpriteName(string code, FighterPicture picture)
        => $"{code}-view{picture.View}-image{picture.Frame.Image}-group{picture.Frame.Group}";

    public static string AnimationName(string code, string animation, int view) => $"{code}-{animation}-view{view}";

    /// <summary>The animation with its eight directions, which a component plays.</summary>
    public static string DirectionalName(string code, string animation) => $"{code}-{animation}";

    public static Guid DirectionalId(string code, string animation) => Ids.For("directionalAnim2d:" + DirectionalPath(code, animation));

    private static string DirectionalPath(string code, string animation) => PathOf(code, DirectionalName(code, animation) + ".directionalAnim2d");

    public static void Write(IReadOnlyList<FighterSource> fighters, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(constants);
        foreach (FighterSource fighter in fighters)
        {
            System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, Directory, fighter.Code));
            IReadOnlyDictionary<string, Guid> sprites = WriteSprites(fighter);
            foreach (FighterAnimation animation in fighter.Animations)
            {
                Guid[] views = Enumerable.Range(0, animation.Views.Count)
                    .Select(view => WriteAnimation(fighter.Code, animation, view, sprites, constants.FramesPerSecond))
                    .ToArray();
                WriteDirections(fighter.Code, animation.Name, views, constants.FighterViews);
            }
        }
    }

    /// <summary>The sheet and its sprites. A picture shown at two places gives two sprites on the same pixels.</summary>
    private static IReadOnlyDictionary<string, Guid> WriteSprites(FighterSource fighter)
    {
        FighterSheet sheet = FighterSheet.Build(fighter);
        Guid texture = TitleScreenAssetWriter.WriteTexture(sheet.Image, fighter.Code, Path.Combine(Directory, fighter.Code));

        var sprites = new Dictionary<string, Guid>();
        foreach (FighterPicture picture in fighter.Animations.SelectMany(animation => animation.Views).SelectMany(view => view))
        {
            string name = SpriteName(fighter.Code, picture);
            if (sprites.ContainsKey(name))
                continue;

            string path = PathOf(fighter.Code, name + ".sprite");
            var sprite = new SpriteData(Ids.For("sprite:" + path))
            {
                Name = name,
                SpriteSheetAssetId = texture,
                PositionInTexture = sheet.Place(picture),
                // The ground point under the fighter, from the top-left corner of the picture.
                Origin = new Point(FighterArchiveLoader.LocalOrigin - picture.Group.LocalX, FighterArchiveLoader.LocalOrigin - picture.Group.LocalY),
            };
            Save(sprite, sprite.Id, name, path);
            sprites.Add(name, sprite.Id);
        }

        return sprites;
    }

    /// <summary>One view of an animation: a track of pictures, dated in seconds. Returns its id.</summary>
    private static Guid WriteAnimation(
        string code, FighterAnimation animation, int view, IReadOnlyDictionary<string, Guid> sprites, double stepsPerSecond)
    {
        const string body = "body";
        IReadOnlyList<FighterPicture> pictures = animation.Views[view];
        var track = new Animation2dTrackData
        {
            LaneId = body,
            Name = body,
            TargetPartId = body,
            Property = Animation2dTrackProperty.Sprite,
        };
        int steps = 0;
        foreach (FighterPicture picture in pictures)
        {
            track.SpriteKeyframes.Add(new Animation2dGuidKeyframeData((float)(steps / stepsPerSecond), sprites[SpriteName(code, picture)]));
            steps += picture.Steps;
        }

        // The engine takes the time of the last key as the length: without this key the last picture would not stay.
        track.SpriteKeyframes.Add(new Animation2dGuidKeyframeData((float)(steps / stepsPerSecond), track.SpriteKeyframes[^1].Value));

        string name = AnimationName(code, animation.Name, view);
        string path = PathOf(code, name + ".anim2d");
        var data = new Animation2dData(Ids.For("anim2d:" + path)) { Name = name, AnimationType = animation.Loops ? AnimationType.Loop : AnimationType.Once };
        data.Parts.Add(new Animation2dPartData { Id = body, Name = body, DefaultSpriteId = track.SpriteKeyframes[0].Value });
        data.Tracks.Add(track);
        // The component plays one view for the logic: the event comes once.
        foreach (FighterAnimationEvent animationEvent in animation.Events)
            data.Events.Add(new AnimationEventAsset((float)(animationEvent.Step / stepsPerSecond), animationEvent.Name));
        Save(data, data.Id, name, path);
        return data.Id;
    }

    /// <summary>
    /// Eight directions from the five drawn views and the mirrors of three. The game counts its sectors from the back of the
    /// fighter, two per direction, and the engine its angles from the front, in the same sense. The front comes first: the
    /// first direction drives the logic, whatever the camera.
    /// </summary>
    private static void WriteDirections(string code, string animation, Guid[] views, IReadOnlyList<FighterView> sectors)
    {
        const int count = 8;
        string path = DirectionalPath(code, animation);
        var data = new DirectionalAnimation2dData(DirectionalId(code, animation)) { Name = DirectionalName(code, animation) };
        for (int i = 0; i < count; i++)
        {
            FighterView view = sectors[(i + count / 2) % count * (sectors.Count / count)];
            data.Directions.Add(new DirectionalAnimation2dDirection
            {
                AngleDegrees = i * 360f / count, AnimationId = views[view.View], FlipX = view.Mirrored,
            });
        }

        Save(data, data.Id, data.Name, path);
    }

    private static void Save(object asset, Guid id, string name, string relativePath)
    {
        EditorAssetWriterService.SaveAsset(relativePath, asset);
        EditorAssetCatalogService.Add(id, name, relativePath);
    }
}
