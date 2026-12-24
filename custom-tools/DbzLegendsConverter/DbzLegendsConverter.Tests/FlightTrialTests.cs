using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Tests;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>The worlds where the flight is tried, and the camera of the fight.</summary>
public sealed class FlightTrialTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    public static TheoryData<string> Names => new(FlightTrialWriter.Names);

    private Dictionary<string, Entity> Entities(string name)
        => project.Json(FlightTrialWriter.WorldPath(name))["entity_references"]!.Select(node =>
        {
            var entity = new Entity();
            entity.Load((JObject)node["entity"]!);
            return entity;
        }).ToDictionary(entity => entity.Name);

    [Theory]
    [MemberData(nameof(Names))]
    public void Each_trial_has_two_fighters_that_can_fly(string name)
    {
        var world = new World();
        world.Load(project.Json(FlightTrialWriter.WorldPath(name)));
        Assert.Equal(name == FlightTrialWriter.MeleeName ? "DbzLegendsGame.Battle.MeleeTrialScript" : "DbzLegendsGame.Battle.FlightTrialScript", world.GameplayProxyClassName);
        Assert.Equal(1f / 60, world.CharacterMotionFixedTimeStep);
        Assert.Equal(BattleArenaWriter.OpeningPath, project.Files[world.StartupCutsceneAssetId]);

        Dictionary<string, Entity> entities = Entities(name);
        float height = name == FlightTrialWriter.AirName ? 400 : 0;
        Assert.Equal(new Vector3(160, 0, 0), entities["player"].RootComponent.LocalPosition);
        Assert.Equal(new Vector3(-160, height, 0), entities["opponent"].RootComponent.LocalPosition);
        foreach ((string fighter, string code) in new[] { ("player", "gkn"), ("opponent", "ghn") })
        {
            SceneComponent root = entities[fighter].RootComponent;
            Assert.Equal(fighter == "player" ? -1 : 1, Vector3.Transform(-Vector3.UnitZ, root.LocalOrientation).X, 1e-5f);
            var volume = Assert.Single(root.Children.OfType<CollisionComponent>());
            Assert.Equal((PhysicsType.Kinetic, "Fighter"), (volume.PhysicsDefinition.PhysicsType, volume.PhysicsDefinition.ProfileName));
            Assert.Equal(new Vector3(50), Assert.IsType<Box>(Assert.Single(volume.Fixtures).Shape).Size);
            CharacterControllerSettings controller = entities[fighter].GetRequiredComponent<CharacterControllerComponent>().Settings;
            Assert.Equal(("Fighter", 25f, 50f, 0.25f), (controller.ProfileName, controller.Radius, controller.Height, controller.SkinWidth));

            var sprite = Assert.Single(root.Children.OfType<AnimatedSpriteComponent>());
            // At rest first, then every animation the game can ask for.
            Assert.Equal($"{code}-idle-ground", Path.GetFileNameWithoutExtension(project.Files[sprite.DirectionalAnimationAssetIds[0]]));
            Assert.Equal(
                new[]
                {
                    FighterAnimator.IdleOnGround, FighterAnimator.IdleInAir, FighterAnimator.ForwardStart, FighterAnimator.Forward, FighterAnimator.ForwardSteep,
                    FighterAnimator.BackStart, FighterAnimator.Back, FighterAnimator.ChargeStart, FighterAnimator.Charge, FighterAnimator.Exhausted,
                }.Concat(name == FlightTrialWriter.MeleeName ? FighterMeleeAnimations.Definitions.Select(definition => definition.Name) : []).Select(animation => $"{code}-{animation}").Order(),
                sprite.DirectionalAnimationAssetIds.Select(id => Path.GetFileNameWithoutExtension(project.Files[id])).Order());
            Assert.Equal(0, entities[fighter + "-shadow"].RootComponent.LocalPosition.Y);
        }
    }

    [Fact]
    public void The_walls_leave_the_places_of_the_game_to_a_fighter()
    {
        Entity[] walls = Entities(FlightTrialWriter.GroundName).Values.Where(entity => entity.Name.StartsWith("limit-")).ToArray();
        Assert.Equal(6, walls.Length);
        bool IsFree(Vector3 place) => walls.All(wall =>
        {
            var volume = (CollisionComponent)wall.RootComponent;
            Vector3 reach = ((Box)volume.Fixtures[0].Shape).Size / 2 + new Vector3(25), way = place - volume.LocalPosition;
            return MathF.Abs(way.X) > reach.X || MathF.Abs(way.Y) > reach.Y || MathF.Abs(way.Z) > reach.Z;
        });

        var middle = new Vector3(0, 384, 0);
        foreach (Vector3 side in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
            Assert.Equal((true, false), (IsFree(middle + side * 479.9f), IsFree(middle + side * 480.1f)));
        foreach (int side in new[] { -1, 1 })
            Assert.Equal((true, false), (IsFree(middle + Vector3.UnitY * 383.9f * side), IsFree(middle + Vector3.UnitY * 384.1f * side)));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Each_trial_has_a_file_that_opens_it(string name)
    {
        JObject trial = project.Json(name + ".json"), game = project.Json(ProjectWriter.ProjectFileName);
        Assert.Equal(FlightTrialWriter.WorldPath(name), (string)trial["FirstWorldLoaded"]!);
        Assert.Equal("", (string?)trial["FirstScreenName"] ?? "");
        foreach (JObject settings in new[] { trial, game })
        {
            settings.Remove("FirstWorldLoaded");
            settings.Remove("FirstScreenName");
        }

        Assert.Equal(game.ToString(), trial.ToString());
    }

    // Decided by the coordinator on 2026-12-23: what matters is that each fighter is there, whole.
    [Theory]
    [InlineData(960, 720)]
    [InlineData(1280, 720)]
    public void The_camera_keeps_both_fighters_whole_in_a_covered_picture(int width, int height)
    {
        Entity camera = Entities(FlightTrialWriter.GroundName)["camera"];
        var group = camera.GetRequiredComponent<TargetGroupCameraComponent>();
        var view = (PerspectiveCameraComponent)camera.RootComponent;
        var player = new Entity { Name = "player", RootComponent = new TransformComponent() };
        var opponent = new Entity { Name = "opponent", RootComponent = new TransformComponent() };
        using var world = new HeadlessWorld(width, height);
        world.Add(player, opponent, camera);

        (float left, float right, float up, float down) = LargestPicture();
        BattleStageSettings stage = BattleFlightDataWriter.Stage(project.Flight.Constants, project.Constants);
        var backdrop = new StaticModelComponent();
        Vector3[] places =
        [
            .. from x in new[] { -480, -160, 160, 480 } from y in new[] { 0, 384, 768 } from z in new[] { -480, 0, 480 } select new Vector3(x, y, z),
        ];
        for (int i = 0; i < places.Length; i++)
        {
            for (int j = i; j < places.Length; j++)
            {
                player.RootComponent.LocalPosition = places[i];
                opponent.RootComponent.LocalPosition = places[j];
                group.SnapToTargets();
                world.Run(1 / 60.0, 60);

                Matrix pose = view.WorldMatrixNoScale, projection = view.ViewMatrix * view.ProjectionMatrix;
                foreach (Vector3 place in new[] { places[i], places[j] })
                {
                    foreach ((float x, float y) in new[] { (-left, up), (right, up), (-left, -down), (right, -down) })
                    {
                        Vector4 seen = Vector4.Transform(new Vector4(place + pose.Right * x + pose.Up * y, 1), projection);
                        Assert.True(seen.W > view.NearPlane && MathF.Abs(seen.X) <= seen.W && MathF.Abs(seen.Y) <= seen.W,
                            $"{place} is cut when the fighters are at {places[i]} and {places[j]}: {seen.X / seen.W}, {seen.Y / seen.W}");
                    }

                    // The angle that keeps the feet in front of the shadow (FlightTrialWriter).
                    if (place.Y == 0)
                    {
                        Vector3 toEye = pose.Translation - place;
                        Assert.InRange(MathHelper.ToDegrees(MathF.Atan2(toEye.Y, new Vector2(toEye.X, toEye.Z).Length())), FlightTrialWriter.SmallestSight, 90);
                    }
                }

                ArenaScript.PlaceBackdrop(view, backdrop, stage);
                Matrix panel = Matrix.CreateFromQuaternion(backdrop.LocalOrientation) * Matrix.CreateTranslation(backdrop.LocalPosition);
                foreach (float x in new[] { -1f, 1f })
                    ArenaView.Column(view, pose, (float)width / height, panel, x, ArenaScript.GroundPlace(view, stage));
            }
        }
    }

    // In the game, 10 % of these places have a cloud near the camera that covers more than 5 % of the picture (its camera formula,
    // checked in PCSX-Redux on 2026-12-24).
    [Fact]
    public void A_blow_up_does_not_bring_a_cloud_in_front_of_the_camera()
    {
        Dictionary<string, Entity> entities = Entities(FlightTrialWriter.GroundName);
        Entity camera = entities["camera"];
        var group = camera.GetRequiredComponent<TargetGroupCameraComponent>();
        var view = (PerspectiveCameraComponent)camera.RootComponent;
        Vector3[] clouds = entities.Values.Where(entity => entity.Name.StartsWith("cloud-")).Select(entity => entity.RootComponent.LocalPosition).ToArray();
        Assert.Equal(80, clouds.Length);
        var player = new Entity { Name = "player", RootComponent = new TransformComponent() };
        var opponent = new Entity { Name = "opponent", RootComponent = new TransformComponent() };
        using var world = new HeadlessWorld(960, 720);
        world.Add(player, opponent, camera);

        double WhitenedShare()
        {
            int whitened = 0, places = 0;
            foreach (int x in Enumerable.Range(-4, 9))
            {
                foreach (int z in Enumerable.Range(-4, 9))
                {
                    foreach (int height in new[] { 320, 544, 744, 768 })
                    {
                        player.RootComponent.LocalPosition = new Vector3(x * 120, height, z * 120);
                        opponent.RootComponent.LocalPosition = new Vector3(x * 120, 0, z * 120);
                        group.SnapToTargets();
                        world.Run(1 / 30.0, 60);
                        places++;
                        if (clouds.Sum(cloud => NearCloudCover(view, cloud)) > 0.05)
                            whitened++;
                    }
                }
            }

            return (double)whitened / places;
        }

        Assert.Equal(0, WhitenedShare());
        // The limit of the game, without its lowered target: the check sees the defect.
        group.SetDistanceRange(728, 3840);
        Assert.InRange(WhitenedShare(), 0.2, 1);
    }

    /// <summary>The part of the picture that the rectangle of a cloud covers, 0 when it is 1000 units away or more.</summary>
    private static float NearCloudCover(PerspectiveCameraComponent view, Vector3 cloud)
    {
        const float halfWidth = 240, halfHeight = 80;
        Matrix pose = view.WorldMatrixNoScale, projection = view.ViewMatrix * view.ProjectionMatrix;
        Vector4 low = Vector4.Transform(new Vector4(cloud - pose.Right * halfWidth - pose.Up * halfHeight, 1), projection);
        Vector4 high = Vector4.Transform(new Vector4(cloud + pose.Right * halfWidth + pose.Up * halfHeight, 1), projection);
        if (low.W <= view.NearPlane || low.W >= 1000)
            return 0;

        float Length(float from, float to) => Math.Max(0, Math.Min(1, to) - Math.Max(-1, from)) / 2;
        return Length(low.X / low.W, high.X / high.W) * Length(low.Y / low.W, high.Y / high.W);
    }

    /// <summary>The largest reach of a picture of the 36 archives around the point between the feet, in world units.</summary>
    private (float Left, float Right, float Up, float Down) LargestPicture()
    {
        var pictures = project.Fighters.SelectMany(fighter => fighter.Animations).SelectMany(animation => animation.Views).SelectMany(view => view)
            .Select(picture => (Left: 128 - picture.Group.LocalX, Up: 128 - picture.Group.LocalY, picture.Image.Width, picture.Image.Height)).ToArray();
        float scale = project.Constants.FighterUnitsPerPixel;
        // A mirrored picture has its sides exchanged.
        float side = pictures.Max(picture => Math.Max(picture.Left, picture.Width - picture.Left)) * scale;
        return (side, side, pictures.Max(picture => picture.Up) * scale, pictures.Max(picture => picture.Height - picture.Up) * scale);
    }
}
