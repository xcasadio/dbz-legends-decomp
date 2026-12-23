using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Where a blast leaves from, and its direction, a unit vector.</summary>
public readonly record struct KiBlastAim(Vector3 Position, Vector3 Direction)
{
    /// <summary>
    /// The aim goes from the ground point of the shooter to that of the opponent, as in the game: the blasts of two fighters at
    /// the same height fly level, at the height of the hand. The slope chooses the hand.
    /// </summary>
    /// <param name="facing">Where the shooter looks, level: used when the opponent is right above or below.</param>
    /// <param name="offset">Added to the place of the opponent.</param>
    public static KiBlastAim At(KiAttackSettings settings, FighterKiAttackStats stats, Vector3 shooter, Vector3 facing, Vector3 opponent, Vector3 offset)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(stats);
        Vector3 way = opponent + offset - shooter;
        var level = new Vector3(way.X, 0, way.Z);
        float distance = level.Length();
        Vector3 forward = distance > 0 ? level / distance : facing;
        Vector3 direction = way == Vector3.Zero ? facing : Vector3.Normalize(way);

        float slope = MathHelper.ToDegrees(MathF.Atan2(way.Y, distance));
        HandPlace hand = slope > settings.HighAimDegrees ? stats.HighHand : slope < -settings.LowAimDegrees ? stats.LowHand : stats.LevelHand;
        return new KiBlastAim(shooter + forward * hand.Forward + Vector3.UnitY * hand.Height, direction);
    }
}
