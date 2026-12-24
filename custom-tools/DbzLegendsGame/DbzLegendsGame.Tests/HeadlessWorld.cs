using System.Reflection;
using System.Runtime.CompilerServices;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Application.Components.Physics;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Tests;

/// <summary>
/// A world of the engine that plays without a window: its real physics, characters and cameras, over a game built without its
/// constructor. The engine opens its internal members to its own tests only, so the few this needs are reached by reflection: a
/// member renamed in the engine fails here with its name.
/// </summary>
internal sealed class HeadlessWorld : IDisposable
{
    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly MethodInfo Enter = typeof(World).GetMethod("AddRuntimeEntityImmediate", AnyInstance)
        ?? throw new MissingMethodException(nameof(World), "AddRuntimeEntityImmediate");

    private readonly CasaEngineGame _game = (CasaEngineGame)RuntimeHelpers.GetUninitializedObject(typeof(CasaEngineGame));
    private readonly PhysicsWorld _physics = new(useExternalViewManagement: true);

    /// <param name="world">The world to play; an empty one by default.</param>
    public HeadlessWorld(int width = 960, int height = 720, World? world = null)
    {
        // The table belongs to the whole process, and the classes of tests run together.
        lock (Enter)
            BattleCollision.Register(GameSettings.PhysicsEngineSettings.CollisionProfiles);
        World = world ?? new World { Name = "headless" };
        World.CharacterMotionFixedTimeStep = 1f / 60;

        var manager = (GameManager)RuntimeHelpers.GetUninitializedObject(typeof(GameManager));
        SetField(manager, "<ViewManager>k__BackingField", new CasaEngine.Framework.Rendering.ViewManager());
        SetField(_game, "<GameManager>k__BackingField", manager);
        // A sprite looks for what draws it: there is nothing here.
        SetField(_game, "_components", new GameComponentCollection(), typeof(Game));
        SetField(_game, "_screenSizeWidth", width);
        SetField(_game, "_screenSizeHeight", height);
        SetProperty(nameof(World.Game), _game);
        SetProperty(nameof(World.PhysicsWorld), _physics);
        _game.ExecutionPolicy = GameplayExecutionPolicies.Runtime;
    }

    public World World { get; }

    public void Add(params Entity[] entities)
    {
        // A camera that enters reads the size of the screen, which only the policy of the editor has here.
        _game.ExecutionPolicy = GameplayExecutionPolicies.EditorPreview;
        foreach (Entity entity in entities)
            Enter.Invoke(World, [entity]);
        _game.ExecutionPolicy = GameplayExecutionPolicies.Runtime;
    }

    /// <summary>Plays a time at a number of frames per second.</summary>
    public void Run(double seconds, int rate, Action? eachFrame = null)
    {
        for (int i = (int)Math.Round(seconds * rate); i > 0; i--)
        {
            eachFrame?.Invoke();
            World.Update(1f / rate);
        }
    }

    public void Dispose() => _physics.Dispose();

    private void SetProperty(string name, object value) => typeof(World).GetProperty(name, AnyInstance)!.SetValue(World, value);

    /// <param name="type">The class that has the field; the one of the owner by default.</param>
    private static void SetField(object owner, string name, object value, Type? type = null)
    {
        type ??= owner.GetType();
        (type.GetField(name, AnyInstance) ?? throw new MissingFieldException(type.Name, name)).SetValue(owner, value);
    }
}
