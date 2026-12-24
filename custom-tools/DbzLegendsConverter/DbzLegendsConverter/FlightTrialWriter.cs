using CasaEngine.EditorServices;
using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the worlds where the flight and the melee are tried: the arena, the places and the fighters of the duel, with an
/// opponent on the ground or in the air. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class FlightTrialWriter
{
    public const string GroundName = "fighter-flight";
    public const string AirName = "fighter-flight-air";
    public const string MeleeName = "fighter-melee";

    // A choice for the trial: about half of the height of the arena.
    private const float AirHeight = 400;

    // The smallest angle, in degrees, at which the camera of the fight sees the ground under a fighter.
    public const double SmallestSight = 4.5;

    public static readonly IReadOnlyList<string> Names = [GroundName, AirName, MeleeName];

    public static string WorldPath(string name) => FighterWorldWriter.FilePath(name, ".world");

    public static void Write(IReadOnlyList<BattleArenaAssets> arenas, IReadOnlyList<FighterSource> fighters,
        VsExeConstants constants, BattleFlightConstants flight)
    {
        ArgumentNullException.ThrowIfNull(arenas);
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(flight);

        BattleArenaAssets arena = arenas.Single(assets => assets.Source.Number == FighterWorldWriter.DuelArena);
        FighterSource player = fighters.Single(source => source.Code == FighterWorldWriter.DuelPlayer);
        FighterSource opponent = fighters.Single(source => source.Code == FighterWorldWriter.DuelOpponent);
        // The axes of the game: y down, z away.
        var playerPlace = new Vector3(flight.PlayerStart.X, -flight.PlayerStart.Y, -flight.PlayerStart.Z);
        var opponentPlace = new Vector3(flight.OpponentStart.X, -flight.OpponentStart.Y, -flight.OpponentStart.Z);
        BattleArenaShot opening = BattleArenaCamera.Opening(constants);
        foreach (string name in Names)
        {
            Vector3 place = opponentPlace + (name == AirName ? Vector3.UnitY * AirHeight : Vector3.Zero);
            World world = BattleArenaWorlds.Build(arena.Source, constants, name, WorldPath(name));
            world.GameplayProxyClassName = (name == MeleeName ? typeof(MeleeTrialScript) : typeof(FlightTrialScript)).FullName;
            world.StartupCutsceneAssetId = arena.Opening;

            // The same for both, so that the nearer fighter is drawn in front.
            float depthOffset = DepthOffset([player, opponent], name, constants);

            Entity camera = BattleArenaCamera.BuildEntity(name, constants, opening);
            BattleArenaCamera.AddCombatFraming(camera, flight, FlightTrialMode.PlayerName, FlightTrialMode.OpponentName);
            EditorWorldWriter.SaveWorld(world,
            [
                camera, .. arena.BuildScenery(name), .. BattleArenaLimits.Build(name, flight),
                .. BattleArenaCloudWriter.BuildEntities(name, arena.Source.Number, flight),
                BuildFighter(name, FlightTrialMode.PlayerName, player, playerPlace, place, constants, depthOffset),
                FighterWorldWriter.BuildShadow(name, FlightTrialMode.PlayerName + FlightTrialMode.ShadowSuffix, playerPlace.X, playerPlace.Z, constants),
                BuildFighter(name, FlightTrialMode.OpponentName, opponent, place, playerPlace, constants, depthOffset),
                FighterWorldWriter.BuildShadow(name, FlightTrialMode.OpponentName + FlightTrialMode.ShadowSuffix, place.X, place.Z, constants),
            ]);
            EditorAssetCatalogService.Add(world.Id, name, world.FileName);
        }
    }

    /// <summary>How much nearer to the camera a world draws these fighters.</summary>
    public static float DepthOffset(IEnumerable<FighterSource> fighters, string worldName, VsExeConstants constants)
        => FighterWorldWriter.DepthOffset(
            fighters.Select(fighter => RowsBelowGroundPoint(fighter, worldName)).DefaultIfEmpty().Max(), constants, MathHelper.ToRadians((float)SmallestSight));

    /// <summary>The rows of visible pixels under the ground point, in all the pictures a world shows.</summary>
    public static int RowsBelowGroundPoint(FighterSource fighter, string worldName)
        => Animations(fighter, worldName).Max(animation => FighterWorldWriter.RowsBelowGroundPoint(fighter, animation));

    /// <summary>The animations a world uses, the one of the start of a battle first: without those of the blows
    /// where the fighters only fly, and without those of the super attacks, which only the doubles of a scene show.</summary>
    public static IEnumerable<string> Animations(FighterSource fighter, string worldName)
        => fighter.Animations.Select(animation => animation.Name)
            .Where(name => !name.StartsWith(SuperSceneRoles.AnimationPrefix, StringComparison.Ordinal))
            .Where(name => worldName is not (GroundName or AirName) || FighterMeleeAnimations.Definitions.All(melee => melee.Name != name))
            .OrderByDescending(name => name == FighterSource.IdleOnGround);

    /// <summary>A fighter that flies: its volume and its pictures on a root between its feet, moved by a character controller.</summary>
    internal static Entity BuildFighter(string worldName, string name, FighterSource fighter, Vector3 place, Vector3 opponent,
        VsExeConstants constants, float depthOffset)
    {
        Vector3 facing = opponent - place;
        var root = new TransformComponent
        {
            Name = name,
            LocalPosition = place,
            // The forward of an entity is -Z.
            LocalOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-facing.X, -facing.Z)),
        };

        var volume = new CollisionComponent(Ids.For($"component:{worldName}:{name}:volume")) { Name = "volume" };
        volume.PhysicsDefinition.PhysicsType = PhysicsType.Kinetic;
        volume.PhysicsDefinition.ProfileName = BattleCollision.FighterProfile;
        volume.Fixtures.Add(new ColliderFixture(new Box { Size = new Vector3(BattleCollision.FighterSize) }));
        root.AddChildComponent(volume);

        var sprite = new AnimatedSpriteComponent
        {
            Name = "sprite",
            // The game draws a fighter parallel to the screen (DrawFighterSprite @ 0x800477EC).
            OrientationMode = SpriteOrientationMode.FaceCamera,
            DepthOffset = depthOffset,
            LocalScale = new Vector3(constants.FighterUnitsPerPixel),
        };
        sprite.DirectionalAnimationAssetIds.AddRange(Animations(fighter, worldName).Select(animation => FighterWriter.DirectionalId(fighter.Code, animation)));
        root.AddChildComponent(sprite);

        var entity = new Entity(Ids.For($"entity:{worldName}:{name}")) { Name = name, RootComponent = root };
        var controller = new CharacterControllerComponent { Name = "controller" };
        controller.Settings.ProfileName = BattleCollision.FighterProfile;
        entity.AddComponent(controller);
        return entity;
    }
}
