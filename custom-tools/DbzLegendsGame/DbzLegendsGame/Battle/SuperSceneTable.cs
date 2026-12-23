using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The super attack scenes: who plays which one, and what each one does to the battle.</summary>
public sealed record SuperSceneTable
{
    public required IReadOnlyList<SuperScene> Scenes { get; init; }
    public required IReadOnlyList<SuperSceneCharacter> Characters { get; init; }

    /// <summary>The scenes that some characters play together instead of their own.</summary>
    public required IReadOnlyList<SuperSceneGroup> Groups { get; init; }

    public required IReadOnlyList<SuperSceneBonus> Bonuses { get; init; }

    /// <summary>Where the team of the attacker stands after a scene: the attacker, then its teammates. World units.</summary>
    public required IReadOnlyList<SuperScenePlace> AttackerPlaces { get; init; }

    /// <summary>Where the team of the target stands after a scene: the target, then its teammates. World units.</summary>
    public required IReadOnlyList<SuperScenePlace> TargetPlaces { get; init; }

    /// <exception cref="KeyNotFoundException">No scene has this number.</exception>
    public SuperScene SceneOf(int number)
        => Scenes.FirstOrDefault(scene => scene.Number == number) ?? throw new KeyNotFoundException($"No super attack scene {number}.");

    /// <param name="number">The number of the character, 1 to 38.</param>
    /// <exception cref="KeyNotFoundException">No character has this number.</exception>
    public SuperSceneCharacter CharacterOf(int number)
        => Characters.FirstOrDefault(character => character.Number == number)
           ?? throw new KeyNotFoundException($"No super attack scene for the character {number}.");
}

/// <param name="Name">The name of its assets.</param>
/// <param name="Damage">The health the target loses.</param>
/// <param name="Music">The name of the music asset.</param>
public sealed record SuperScene(int Number, string Name, int Damage, string Music);

/// <param name="Scenes">The scenes it plays, one after the other.</param>
public sealed record SuperSceneCharacter(int Number, IReadOnlyList<int> Scenes);

/// <summary>The scene of an attacker whose first teammates are the same character as itself.</summary>
/// <param name="Teammates">How many of them, 0 for the attacker alone.</param>
public sealed record SuperSceneGroup(int Character, int Teammates, int Scene);

/// <summary>A place in the arena, in world units.</summary>
public sealed record SuperScenePlace(float X, float Y, float Z)
{
    public Vector3 ToVector3() => new(X, Y, Z);
}

/// <summary>The points a character adds to the damage of a scene.</summary>
public sealed record SuperSceneBonus(int Scene, int Character, int Damage);
