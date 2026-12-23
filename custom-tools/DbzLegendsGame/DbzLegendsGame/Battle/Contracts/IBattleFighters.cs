using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What the rules of the teams and the super attacks can ask of the fighters.</summary>
public interface IBattleFighters
{
    /// <summary>The time of the battle, in seconds. It stops while every fighter is suspended.</summary>
    float Time { get; }

    FighterSnapshot StateOf(int seat);

    /// <summary>To drain at the end of a super attack, and nowhere else.</summary>
    FighterHealth HealthOf(int seat);

    void SetOrderSource(int seat, IFighterOrderSource source);

    /// <summary>Stops the time of a fighter, or lets it go on from where it was.</summary>
    void SetSuspended(int seat, bool isSuspended);

    /// <summary>Whether the fighter can face another opponent: not for a while after a hit.</summary>
    bool CanChangeTarget(int seat);

    void SetTarget(int seat, int target);

    /// <summary>Has a teammate play the assist attack, the answer to <see cref="AssistRequested"/>.</summary>
    /// <returns>Whether it could.</returns>
    bool Assist(int seat, int target);

    void ResetCombos();

    /// <summary>Gives a fighter all its ki.</summary>
    void RefillKi(int seat);

    /// <summary>Puts a fighter somewhere, standing and free of what it was doing.</summary>
    void Place(int seat, Vector3 position);
}
