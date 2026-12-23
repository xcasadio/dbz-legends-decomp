using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The questions of the rules about the bodies in the world.</summary>
public interface IBattleSpace
{
    /// <summary>Whether a blow that sweeps from a point to another one touches the body of a fighter.</summary>
    /// <param name="target">The seat of the fighter.</param>
    bool Touches(int target, Vector3 from, Vector3 to);

    /// <summary>The seat of another fighter that a movement runs into, or null.</summary>
    /// <param name="mover">The seat of the fighter that moves.</param>
    /// <param name="ignored">A fighter that does not count.</param>
    int? FighterInWay(int mover, int ignored, Vector3 movement);
}
