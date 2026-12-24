using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the worlds that show the fighters at rest in an arena: one per archive, and a duel at the places and with the framing
/// of the start of a battle. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class FighterWorldWriter
{
    public const string ShadowName = "fighter-shadow";
    public const string PreviewCameraName = "fighter-preview-camera";
    public const string DuelCameraName = "fighter-duel-camera";
    public const string DuelName = "fighter-duel";

    /// <summary>The duel measured in the emulator: its arena, and the codes of its two fighters.</summary>
    public const int DuelArena = 4;
    public const string DuelPlayer = "gkn", DuelOpponent = "ghn";

    public const int PreviewArena = 1;

    // Choices for the preview, not values of the game. At this distance a pixel of a fighter is a pixel of a picture of 240
    // lines; the focus is under the ground because the middle of the view is near the bottom of the screen.
    private const float PreviewFocusHeight = -80;
    private const float PreviewSide = 60;
    private const float PreviewAirHeight = 100;
    private const float FacingDegrees = 180;

    // Enough to keep the shadow out of the plane of the ground.
    private const float ShadowDepthOffset = 1;

    public static string FilePath(string name, string extension) => Path.Combine(FighterWriter.Directory, name + extension);

    public static string PreviewName(string code) => $"{code}-preview";

    public static string PreviewPath(string code) => FighterWriter.PathOf(code, PreviewName(code) + ".world");

    public static BattleArenaShot PreviewShot(VsExeConstants constants)
        => new(PreviewFocusHeight, constants.ProjectionDistance * constants.FighterUnitsPerPixel,
            BattleArenaCamera.Radians(constants.CameraPitch), FacingDegrees);

    /// <summary>The framing of the game for two fighters at their first places, on the ground (RunBattleCameraTask).</summary>
    public static BattleArenaShot DuelShot(BattleFlightConstants flight)
    {
        int gap = Math.Abs(flight.PlayerStart.X - flight.OpponentStart.X);
        return new BattleArenaShot(
            -(float)(gap * BattleFlightConstants.CombatDropPerWidth),
            (float)(gap * BattleFlightConstants.CombatDistancePerWidth + (flight.CombatDistanceBase + flight.CombatDistanceBias) / 2.0),
            BattleArenaCamera.Radians(flight.CombatPitch),
            (float)MathHelper.ToDegrees((float)BattleArenaCamera.Radians(flight.CombatYaw)));
    }

    public static void Write(IReadOnlyList<BattleArenaAssets> arenas, IReadOnlyList<FighterSource> fighters,
        PsxImageDecoder.RgbaImage shadow, VsExeConstants constants, BattleFlightConstants flight)
    {
        ArgumentNullException.ThrowIfNull(arenas);
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(shadow);
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(flight);

        WriteShadow(shadow, constants);

        BattleArenaShot previewShot = PreviewShot(constants);
        Guid previewCamera = WriteCamera(PreviewCameraName, constants, previewShot);
        foreach (FighterSource fighter in fighters)
        {
            string name = PreviewName(fighter.Code);
            float offset = DepthOffset(fighter, constants, previewShot, PreviewSide);
            WriteWorld(name, PreviewPath(fighter.Code), Arena(arenas, PreviewArena), constants, previewShot, previewCamera,
            [
                BuildFighter(name, "on-ground", fighter.Code, FighterSource.IdleOnGround, new Vector3(-PreviewSide, 0, 0), 0, constants, offset),
                BuildShadow(name, "on-ground-shadow", -PreviewSide, 0, constants),
                BuildFighter(name, "in-air", fighter.Code, FighterSource.IdleInAir, new Vector3(PreviewSide, PreviewAirHeight, 0), 0, constants, offset),
                BuildShadow(name, "in-air-shadow", PreviewSide, 0, constants),
            ]);
        }

        BattleArenaShot duelShot = DuelShot(flight);
        Entity[] Duelist(string name, string code, GamePoint start, GamePoint opponent)
        {
            FighterSource fighter = fighters.Single(source => source.Code == code);
            // The axes of the game: y down, z away. The forward of an entity is -Z.
            var place = new Vector3(start.X, -start.Y, -start.Z);
            float yaw = MathF.Atan2(start.X - opponent.X, opponent.Z - start.Z);
            return
            [
                BuildFighter(DuelName, name, code, FighterSource.IdleOnGround, place, yaw, constants,
                    DepthOffset(fighter, constants, duelShot, new Vector2(place.X, place.Z).Length())),
                BuildShadow(DuelName, name + "-shadow", place.X, place.Z, constants),
            ];
        }

        WriteWorld(DuelName, FilePath(DuelName, ".world"), Arena(arenas, DuelArena), constants, duelShot,
            WriteCamera(DuelCameraName, constants, duelShot),
            [
                .. Duelist("player", DuelPlayer, flight.PlayerStart, flight.OpponentStart),
                .. Duelist("opponent", DuelOpponent, flight.OpponentStart, flight.PlayerStart),
            ]);
    }

    /// <summary>
    /// How much nearer to the camera a fighter must be for the ground not to hide what is drawn under its feet: the height of
    /// that part over the sine of the smallest angle at which the camera sees the ground under a fighter.
    /// </summary>
    /// <param name="farthest">The largest distance of a fighter from the middle of the arena.</param>
    public static float DepthOffset(FighterSource fighter, VsExeConstants constants, BattleArenaShot shot, float farthest)
    {
        int rows = Math.Max(RowsBelowGroundPoint(fighter, FighterSource.IdleOnGround), RowsBelowGroundPoint(fighter, FighterSource.IdleInAir));
        return DepthOffset(rows, constants, Math.Atan2(shot.EyeHeight, shot.Radius + farthest));
    }

    /// <param name="rows">The rows of visible pixels under the ground point.</param>
    /// <param name="sight">The smallest angle at which the camera sees the ground under a fighter, in radians.</param>
    public static float DepthOffset(int rows, VsExeConstants constants, double sight)
        => (float)(rows * constants.FighterUnitsPerPixel / Math.Sin(sight)) + ShadowDepthOffset;

    /// <summary>The rows of visible pixels under the ground point, in the pictures of an animation.</summary>
    public static int RowsBelowGroundPoint(FighterSource fighter, string animation)
        => fighter.Animations.Single(candidate => candidate.Name == animation).Views.SelectMany(view => view)
            .Max(picture => Math.Max(0, VisibleHeight(picture.Image) - (FighterArchiveLoader.LocalOrigin - picture.Group.LocalY)));

    // The number of rows down to the last one that has a visible pixel.
    private static int VisibleHeight(PsxImageDecoder.RgbaImage image)
        => Enumerable.Range(0, image.Width * image.Height).Last(i => image.Rgba[i * 4 + 3] != 0) / image.Width + 1;

    private static BattleArenaAssets Arena(IReadOnlyList<BattleArenaAssets> arenas, int number)
        => arenas.Single(arena => arena.Source.Number == number);

    private static void WriteShadow(PsxImageDecoder.RgbaImage shadow, VsExeConstants constants)
    {
        Guid texture = TitleScreenAssetWriter.WriteTexture(shadow, ShadowName, FighterWriter.Directory);
        string path = FilePath(ShadowName, ".sprite");
        var sprite = new SpriteData(Ids.For("sprite:" + path))
        {
            Name = ShadowName,
            SpriteSheetAssetId = texture,
            PositionInTexture = new Rectangle(0, 0, shadow.Width, shadow.Height),
            Origin = new Point(FighterArchiveLoader.LocalOrigin - constants.ShadowGroup.LocalX, FighterArchiveLoader.LocalOrigin - constants.ShadowGroup.LocalY),
        };
        Save(sprite, sprite.Id, ShadowName, path);
    }

    private static Guid WriteCamera(string name, VsExeConstants constants, BattleArenaShot shot)
    {
        CutsceneAsset cutscene = BattleArenaCamera.BuildCutscene(name, constants, shot);
        Save(cutscene, cutscene.Id, name, FilePath(name, ".cutscene"));
        return cutscene.Id;
    }

    private static void WriteWorld(string name, string path, BattleArenaAssets arena, VsExeConstants constants, BattleArenaShot shot,
        Guid camera, IEnumerable<Entity> fighters)
    {
        World world = BattleArenaWorlds.Build(arena.Source, constants, name, path);
        world.StartupCutsceneAssetId = camera;
        EditorWorldWriter.SaveWorld(world, [BattleArenaCamera.BuildEntity(name, constants, shot), .. arena.BuildScenery(name), .. fighters]);
        EditorAssetCatalogService.Add(world.Id, name, path);
    }

    private static Entity BuildFighter(string worldName, string name, string code, string animation, Vector3 place, float yaw,
        VsExeConstants constants, float depthOffset)
    {
        var sprite = new AnimatedSpriteComponent
        {
            Name = name,
            // The game draws a fighter parallel to the screen (DrawFighterSprite @ 0x800477EC).
            OrientationMode = SpriteOrientationMode.FaceCamera,
            DepthOffset = depthOffset,
            LocalPosition = place,
            LocalOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw),
            LocalScale = new Vector3(constants.FighterUnitsPerPixel),
        };
        sprite.DirectionalAnimationAssetIds.Add(FighterWriter.DirectionalId(code, animation));
        return new Entity(Ids.For($"entity:{worldName}:{name}")) { Name = name, RootComponent = sprite };
    }

    /// <summary>A disc that lies on the ground, under the fighter, whatever its height.</summary>
    internal static Entity BuildShadow(string worldName, string name, float x, float z, VsExeConstants constants)
    {
        StaticSpriteComponent sprite = Sprite(worldName, name, ShadowName);
        sprite.LocalPosition = new Vector3(x, 0, z);
        sprite.LocalOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathHelper.PiOver2);
        sprite.LocalScale = new Vector3(constants.ShadowUnitsPerPixel, constants.ShadowUnitsPerPixel, 1);
        sprite.BlendMode = SpriteBlendMode.AlphaBlend;
        sprite.Translucent = true;
        sprite.DepthOffset = ShadowDepthOffset;
        return new Entity(Ids.For($"entity:{worldName}:{name}")) { Name = name, RootComponent = sprite };
    }

    /// <summary>A component that shows a sprite of the project.</summary>
    internal static StaticSpriteComponent Sprite(string worldName, string name, string spriteName)
    {
        var sprite = new StaticSpriteComponent();
        // The name of a sprite can only be given through the data.
        sprite.Load(new JObject
        {
            ["id"] = Ids.For($"component:{worldName}:{name}").ToString(),
            ["name"] = name,
            ["spriteDataName"] = spriteName,
            ["coordinates"] = new JObject
            {
                ["position"] = new JObject { ["x"] = 0, ["y"] = 0, ["z"] = 0 },
                ["scale"] = new JObject { ["x"] = 1, ["y"] = 1, ["z"] = 1 },
                ["rotation"] = new JObject { ["x"] = 0, ["y"] = 0, ["z"] = 0, ["w"] = 1 },
            },
            ["children_component"] = new JArray(),
        });
        return sprite;
    }

    private static void Save(object asset, Guid id, string name, string relativePath)
    {
        System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, FighterWriter.Directory));
        EditorAssetWriterService.SaveAsset(relativePath, asset);
        EditorAssetCatalogService.Add(id, name, relativePath);
    }
}
