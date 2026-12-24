using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>The six invisible walls that keep the fighters in an arena: four sides, the ground and a ceiling.</summary>
public static class BattleArenaLimits
{
    // Thick enough for no step to go through.
    private const float Thickness = 200;

    /// <summary>The places a fighter can take, in CasaEngine axes.</summary>
    public static BoundingBox Places(BattleFlightConstants flight)
    {
        ArgumentNullException.ThrowIfNull(flight);
        return new BoundingBox(
            new Vector3(flight.ArenaMinX, 0, -flight.ArenaMaxZ), new Vector3(flight.ArenaMaxX, -flight.ArenaTop, -flight.ArenaMinZ));
    }

    /// <remarks>The inner face of a wall is half a body behind the last place of a fighter.</remarks>
    public static Entity[] Build(string worldName, BattleFlightConstants flight)
    {
        BoundingBox places = Places(flight);
        var body = new Vector3(BattleCollision.FighterSize / 2);
        Vector3 min = places.Min - body, max = places.Max + body;
        Vector3 middle = (min + max) / 2, size = max - min + new Vector3(2 * Thickness);
        return
        [
            Wall("limit-left", new Vector3(min.X - Thickness / 2, middle.Y, middle.Z), new Vector3(Thickness, size.Y, size.Z)),
            Wall("limit-right", new Vector3(max.X + Thickness / 2, middle.Y, middle.Z), new Vector3(Thickness, size.Y, size.Z)),
            Wall("limit-back", new Vector3(middle.X, middle.Y, min.Z - Thickness / 2), new Vector3(size.X, size.Y, Thickness)),
            Wall("limit-front", new Vector3(middle.X, middle.Y, max.Z + Thickness / 2), new Vector3(size.X, size.Y, Thickness)),
            Wall("limit-ground", new Vector3(middle.X, min.Y - Thickness / 2, middle.Z), new Vector3(size.X, Thickness, size.Z)),
            Wall("limit-ceiling", new Vector3(middle.X, max.Y + Thickness / 2, middle.Z), new Vector3(size.X, Thickness, size.Z)),
        ];

        Entity Wall(string name, Vector3 place, Vector3 extent)
        {
            var volume = new CollisionComponent(Ids.For($"component:{worldName}:{name}")) { Name = name, LocalPosition = place };
            volume.PhysicsDefinition.PhysicsType = PhysicsType.Static;
            volume.Fixtures.Add(new ColliderFixture(new Box { Size = extent }));
            return new Entity(Ids.For($"entity:{worldName}:{name}")) { Name = name, RootComponent = volume };
        }
    }
}
