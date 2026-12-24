using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsConverter;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>The eight directions of the fighters, and the worlds that show them at rest.</summary>
public sealed class FighterWorldTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    // The table at 0x80082E24, written again here: the view, and 0x80 for a mirror.
    private static readonly int[] GameViews = [0, 1, 1, 2, 2, 3, 3, 4, 4, 0x83, 0x83, 0x82, 0x82, 0x81, 0x81, 0];

    private static readonly string[] AllCodes = VsExeConstants.Read(GameData.File(ConverterInputs.VsExe)).FighterFiles.Distinct()
        .Select(file => Path.GetFileNameWithoutExtension(file).ToLowerInvariant()).ToArray();

    public static TheoryData<string> Codes => new(AllCodes);

    public static TheoryData<string> Worlds => new(AllCodes.Select(FighterWorldWriter.PreviewPath).Append(DuelPath));

    private static string DuelPath => FighterWorldWriter.FilePath(FighterWorldWriter.DuelName, ".world");

    private DirectionalAnimation2dData Directions(Guid id)
    {
        var data = new DirectionalAnimation2dData();
        data.Load(project.Json(project.Files[id]));
        return data;
    }

    private IReadOnlyList<Entity> Entities(string world)
        => project.Json(world)["entity_references"]!.Select(node =>
        {
            var entity = new Entity();
            entity.Load((JObject)node["entity"]!);
            return entity;
        }).ToArray();

    private static T Component<T>(IEnumerable<Entity> entities, string name) where T : SceneComponent
        => Assert.IsType<T>(entities.Single(entity => entity.Name == name).RootComponent);

    private static IEnumerable<AnimatedSpriteComponent> Fighters(IEnumerable<Entity> entities)
        => entities.Select(entity => entity.RootComponent).OfType<AnimatedSpriteComponent>();

    private string ShownFile(DirectionalAnimation2dDirection direction) => Path.GetFileNameWithoutExtension(project.Files[direction.AnimationId]);

    [Theory]
    [MemberData(nameof(Codes))]
    public void The_engine_chooses_the_view_of_the_game_from_every_side(string code)
    {
        foreach (FighterAnimation animation in project.Fighters.Single(fighter => fighter.Code == code).Animations)
        {
            DirectionalAnimation2dData data = Directions(FighterWriter.DirectionalId(code, animation.Name));
            var errors = new List<string>();
            data.CollectErrors(project.Files.ContainsKey, errors);
            Assert.Empty(errors);
            Assert.Equal(8, data.Directions.Count);
            // The front leads the logic.
            Assert.Equal((0f, FighterWriter.AnimationName(code, animation.Name, 4)), (data.Directions[0].AngleDegrees, ShownFile(data.Directions[0])));

            for (int sector = 0; sector < 16; sector++)
            {
                // The game counts from the back, the engine from the front; the middle of the sector.
                float angle = DirectionalAnimation2dAngles.Normalize(180 + (sector + 0.5f) * 22.5f);
                DirectionalAnimation2dDirection shown = data.Directions[DirectionalAnimation2dAngles.FindNearest(data.Directions, angle)];
                Assert.Equal(FighterWriter.AnimationName(code, animation.Name, GameViews[sector] & 0x7F), ShownFile(shown));
                Assert.Equal(GameViews[sector] >= 0x80, shown.FlipX);
            }
        }
    }

    [Fact]
    public void Each_animation_of_a_fighter_has_one_set_of_directions()
        // One fighter has the two animations of a super attack scene.
        => Assert.Equal(36 * 24 + 2, project.Files.Values.Count(file =>
            file.StartsWith(FighterWriter.Directory + Path.DirectorySeparatorChar) && file.EndsWith(".directionalAnim2d")));

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Each_world_resolves_its_assets_and_stands_its_fighters_like_the_game(string path)
    {
        var world = new World();
        world.Load(project.Json(path));
        Assert.Equal(path, project.Files[world.Id]);
        Assert.True(world.UsesWindowResolution);

        var cutscene = new CutsceneAsset();
        cutscene.Load(project.Json(project.Files[world.StartupCutsceneAssetId]));
        Assert.True(cutscene.Validate().IsValid);
        Assert.DoesNotContain("frames", project.Json(project.Files[world.StartupCutsceneAssetId]).ToString(), StringComparison.OrdinalIgnoreCase);

        IReadOnlyList<Entity> entities = Entities(path);
        Assert.All(entities.Select(entity => entity.RootComponent).OfType<StaticModelComponent>(), model => Assert.Contains(model.StaticModelAssetId, project.Files));
        Assert.Equal(2, Fighters(entities).Count());
        foreach (AnimatedSpriteComponent fighter in Fighters(entities))
        {
            Assert.Equal(SpriteOrientationMode.FaceCamera, fighter.OrientationMode);
            Assert.Equal(4681 / 4096f, fighter.LocalScale.X, 1e-5f);
            Assert.Equal(4681 / 4096f, fighter.LocalScale.Y, 1e-5f);
            Assert.Contains(Assert.Single(fighter.DirectionalAnimationAssetIds), project.Files);

            var shadow = Component<StaticSpriteComponent>(entities, fighter.Name + "-shadow");
            Assert.Equal(new Vector3(fighter.LocalPosition.X, 0, fighter.LocalPosition.Z), shadow.LocalPosition);
            Assert.Equal(1.5f, shadow.LocalScale.X);
            Assert.Equal((SpriteOrientationMode.World, SpriteBlendMode.AlphaBlend, true), (shadow.OrientationMode, shadow.BlendMode, shadow.Translucent));
            // A sprite is seen from its +Z side: up, here.
            Assert.Equal(1, Vector3.Transform(Vector3.UnitZ, shadow.LocalOrientation).Y, 1e-5f);
            Assert.InRange(shadow.DepthOffset, 0.5f, fighter.DepthOffset);
        }

        JToken reference = project.Json(path)["entity_references"]!.Single(node => (string)node["entity"]!["name"]! == Fighters(entities).First().Name + "-shadow");
        Assert.Contains($"\"{FighterWorldWriter.ShadowName}\"", reference.ToString());
    }

    [Fact]
    public void The_shadow_is_the_whole_disc_centred_on_the_fighter()
    {
        var sprite = new SpriteData();
        sprite.Load(project.Json(FighterWorldWriter.FilePath(FighterWorldWriter.ShadowName, ".sprite")));
        Assert.Equal(new Rectangle(0, 0, 32, 32), sprite.PositionInTexture);
        Assert.Equal(new Point(16, 16), sprite.Origin);
        Assert.Equal(FighterWorldWriter.FilePath(FighterWorldWriter.ShadowName, ".texture"), project.Files[sprite.SpriteSheetAssetId]);
    }

    // The framing measured in the emulator at the start of a battle: pitch 192, distance 1024, target -120, yaw near 2048.
    [Fact]
    public void The_duel_starts_with_the_places_and_the_framing_of_the_game()
    {
        BattleArenaShot shot = FighterWorldWriter.DuelShot(project.Flight.Constants);
        Assert.Equal(-120, shot.FocusHeight);
        Assert.Equal(1024, shot.Distance);
        Assert.Equal(192 * Math.Tau / 4096, shot.Pitch, 1e-6);
        Assert.Equal(180, shot.StartDegrees, 1e-3f);

        IReadOnlyList<Entity> entities = Entities(DuelPath);
        var player = Component<AnimatedSpriteComponent>(entities, "player");
        var opponent = Component<AnimatedSpriteComponent>(entities, "opponent");
        Assert.Equal((new Vector3(160, 0, 0), new Vector3(-160, 0, 0)), (player.LocalPosition, opponent.LocalPosition));
        Assert.Equal(FighterWriter.DirectionalId("gkn", "idle-ground"), Assert.Single(player.DirectionalAnimationAssetIds));
        Assert.Equal(FighterWriter.DirectionalId("ghn", "idle-ground"), Assert.Single(opponent.DirectionalAnimationAssetIds));

        // They face each other; from the first place of the camera the player is on the left and looks to the right.
        SceneComponent camera = Component<PerspectiveCameraComponent>(entities, "camera");
        Vector3 right = Vector3.Transform(Vector3.UnitX, camera.LocalOrientation);
        Assert.True(Vector3.Dot(player.LocalPosition, right) < 0);
        Assert.Equal((FighterWriter.AnimationName("gkn", "idle-ground", 2), false), Seen(player, camera.LocalPosition));
        Assert.Equal((FighterWriter.AnimationName("ghn", "idle-ground", 2), true), Seen(opponent, camera.LocalPosition));
        Assert.Equal(-1, Vector3.Dot(Forward(player), Forward(opponent)), 1e-5f);
    }

    private static Vector3 Forward(SceneComponent fighter) => Vector3.Transform(-Vector3.UnitZ, fighter.LocalOrientation);

    // The rule of the engine (directional-animations.md), written again: right-hand angle about +Y from the forward to the camera.
    private (string Animation, bool Mirrored) Seen(AnimatedSpriteComponent fighter, Vector3 eye)
    {
        Vector3 forward = Forward(fighter), toEye = eye - fighter.LocalPosition;
        float angle = MathHelper.ToDegrees(MathF.Atan2(forward.Z * toEye.X - forward.X * toEye.Z, forward.X * toEye.X + forward.Z * toEye.Z));
        List<DirectionalAnimation2dDirection> directions = Directions(fighter.DirectionalAnimationAssetIds[0]).Directions;
        DirectionalAnimation2dDirection shown = directions[DirectionalAnimation2dAngles.FindNearest(directions, angle)];
        return (ShownFile(shown), shown.FlipX);
    }

    // At 585 units a pixel of a fighter is a pixel of a picture of 240 lines.
    [Fact]
    public void The_preview_shows_one_pixel_for_one_pixel()
        => Assert.Equal(1, 512 * (4681 / 4096.0) / FighterWorldWriter.PreviewShot(project.Constants).Distance, 0.01);

    [Theory]
    [MemberData(nameof(Worlds))]
    public void The_ground_never_hides_the_feet_during_a_turn_of_the_camera(string path)
    {
        IReadOnlyList<Entity> entities = Entities(path);
        BattleArenaShot shot = path == DuelPath ? FighterWorldWriter.DuelShot(project.Flight.Constants) : FighterWorldWriter.PreviewShot(project.Constants);
        foreach (AnimatedSpriteComponent fighter in Fighters(entities).Where(fighter => fighter.LocalPosition.Y == 0))
        {
            string code = Path.GetFileName(project.Files[fighter.DirectionalAnimationAssetIds[0]]).Split('-')[0];
            FighterSource drawn = project.Fighters.Single(source => source.Code == code);
            int rows = new[] { FighterSource.IdleOnGround, FighterSource.IdleInAir }.Max(animation => FighterWorldWriter.RowsBelowGroundPoint(drawn, animation));
            Assert.True(FeetAreInFront(shot, fighter.LocalPosition, rows, fighter.DepthOffset));
            // Without the offset the ground cuts them: the test sees the defect it is for.
            if (rows > 0)
                Assert.False(FeetAreInFront(shot, fighter.LocalPosition, rows, 0));
        }
    }

    private static bool FeetAreInFront(BattleArenaShot shot, Vector3 place, int rows, float depthOffset)
    {
        for (int degrees = 0; degrees < 360; degrees += 5)
        {
            var pose = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathHelper.ToRadians(degrees));
            Vector3 eye = Vector3.Transform(new Vector3(0, shot.EyeHeight, shot.Radius), pose);
            pose *= Quaternion.CreateFromAxisAngle(Vector3.UnitX, -(float)shot.Pitch);
            Vector3 up = Vector3.Transform(Vector3.UnitY, pose), ahead = Vector3.Transform(-Vector3.UnitZ, pose);
            for (int row = 1; row <= rows; row++)
            {
                Vector3 ray = place - up * (row * 4681 / 4096f) - eye;
                // The engine divides the distances by the same factor, exact at the depth of the origin (SpriteDepthOffset).
                float depth = Vector3.Dot(place - eye, ahead);
                float sprite = Vector3.Dot(ray, ahead) * (depth - depthOffset) / depth;
                float ground = Vector3.Dot(ray * (-eye.Y / ray.Y), ahead);
                if (sprite >= ground)
                    return false;
            }
        }

        return true;
    }

    [Fact]
    public void The_worst_fighter_has_8_rows_under_the_ground_point_on_the_ground()
    {
        int OnGround(string code) => project.Fighters.Single(fighter => fighter.Code == code).Animations
            .Single(animation => animation.Name == FighterSource.IdleOnGround).Views.SelectMany(view => view)
            .Max(picture => Enumerable.Range(0, picture.Image.Width * picture.Image.Height).Last(i => picture.Image.Rgba[i * 4 + 3] != 0)
                / picture.Image.Width + 1 - (128 - picture.Group.LocalY));

        Assert.Equal((8, "np"), project.Fighters.Select(fighter => (OnGround(fighter.Code), fighter.Code)).Max());
    }
}
