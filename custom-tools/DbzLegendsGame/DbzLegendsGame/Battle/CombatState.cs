using CasaEngine.Framework.AI.Messaging;
using CasaEngine.Framework.AI.StateMachines;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>What a fighter is doing, from the start to the end. A new state is made each time.</summary>
internal abstract class CombatState : IState<FighterCombat>
{
    // An update that ends on a limit, but for the rounding of the times, has reached it.
    public const float Rounding = 0.00001f;

    public string Name => GetType().Name;

    public abstract FighterAction Action { get; }
    public virtual FighterCondition Condition => FighterCondition.Able;
    public virtual FighterReaction Reaction => FighterReaction.None;

    /// <summary>It follows an attack that hit.</summary>
    public virtual bool IsChained => false;

    /// <summary>The part of the attack, to show it.</summary>
    public virtual AttackProgress Progress => default;

    /// <summary>What the fighter can do instead of this now.</summary>
    public virtual FighterActionSet Allowed(FighterCombat fighter) => default;

    /// <summary>The orders of this update, before the time passes.</summary>
    public virtual void Order(FighterCombat fighter, in FighterOrders orders)
    {
    }

    public virtual void Enter(FighterCombat fighter)
    {
    }

    public virtual void Exit(FighterCombat fighter)
    {
    }

    /// <summary>A blow of this attack touched the opponent, which may have guarded it.</summary>
    public virtual void Touch(bool hasLanded)
    {
    }

    public abstract void Update(FighterCombat fighter, float seconds);

    public bool HandleMessage(FighterCombat fighter, Message message) => false;
}
