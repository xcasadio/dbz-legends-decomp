using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>A place of an arena in a data document, in world units, y up.</summary>
public readonly record struct BattlePlace(float X, float Y, float Z)
{
    public Vector3 ToVector3() => new(X, Y, Z);
}
