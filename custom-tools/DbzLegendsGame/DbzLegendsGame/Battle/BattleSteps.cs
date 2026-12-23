using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Interpolation;
using CasaEngine.Framework.Scene.World;

namespace DbzLegendsGame.Battle;

/// <summary>
/// Runs the rules of a battle at the fixed step of the characters of a world, just before they move, so that a fight does not
/// depend on the frame rate. What follows it is drawn between two steps.
/// </summary>
public sealed class BattleSteps : IDisposable
{
    private readonly World _world;
    private readonly Action<float> _rules;
    private readonly Action? _show;
    private readonly RenderInterpolationClock _clock;

    /// <param name="rules">Reads where the fighters are and gives their orders, for one step in seconds.</param>
    /// <param name="show">Places what follows the fighters, after they moved.</param>
    /// <exception cref="InvalidOperationException">The world has no fixed step for its characters.</exception>
    public BattleSteps(World world, Action<float> rules, Action? show = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(rules);
        if (world.CharacterMotionFixedTimeStep <= 0)
            throw new InvalidOperationException($"The world '{world.Name}' needs a fixed step for its characters.");

        _world = world;
        _rules = rules;
        _show = show;
        _clock = world.RuntimeSystems.CreateRenderInterpolationClock(world.CharacterMotionFixedTimeStep);
        world.CharacterMotion.BeforeStep += _rules;
        world.CharacterMotion.AfterStep += Commit;
    }

    /// <summary>Draws an entity of the world between the places of its two last steps.</summary>
    public void Smooth(Entity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        entity.RootComponent.AttachRenderInterpolation(_clock);
    }

    public void Dispose()
    {
        _world.CharacterMotion.BeforeStep -= _rules;
        _world.CharacterMotion.AfterStep -= Commit;
    }

    private void Commit(float seconds)
    {
        _show?.Invoke();
        // Dated by the time the frame still holds after this step.
        _clock.Commit(_world.CharacterMotion.CurrentStepLateSeconds);
    }
}
