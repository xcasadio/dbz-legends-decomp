using CasaEngine.Framework.Application;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;

namespace DbzLegendsGame.Battle;

/// <summary>What the game keeps from one world to the next: the teams of the battle, how the last one ended and what the players
/// chose in the VS menus. It also goes from one world to the next. Nothing is written to the disk.</summary>
/// <param name="defaultConfiguration">The battle to play when no menu chose one.</param>
/// <param name="changeWorld">Asks for a world by its name; null for a session that never leaves its world.</param>
public sealed class GameSession(BattleConfiguration defaultConfiguration, Action<string>? changeWorld = null)
{
    private bool _isChangingWorld;

    public BattleConfiguration Configuration { get; private set; }
        = defaultConfiguration ?? throw new ArgumentNullException(nameof(defaultConfiguration));

    /// <summary>How the last battle ended; null before the first end and while a new battle is played.</summary>
    public BattleResult? LastResult { get; private set; }

    /// <summary>The last VS mode chosen; null before the first choice.</summary>
    public VsMode? LastMode { get; private set; }

    /// <summary>The fighters of the six places at the last visit (<see cref="TeamSelection.Places"/>).</summary>
    public IReadOnlyList<int> Places { get; private set; } = new int[VsBattle.PlaceCount];

    /// <summary>The session of a running game. The first call makes it; it then lives as long as the game.</summary>
    /// <param name="readDefault">Reads the battle to play when no menu chose one. Called only by the first call.</param>
    public static GameSession Of(CasaEngineGame game, Func<BattleConfiguration> readDefault)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(readDefault);
        if (game.Services.GetService(typeof(GameSession)) is GameSession existing)
            return existing;

        var session = new GameSession(readDefault(), game.GameManager.SetWorldToLoad);
        game.GameManager.WorldLoaded += (_, _) => session.OnWorldLoaded();
        game.Services.AddService(typeof(GameSession), session);
        return session;
    }

    public void SetConfiguration(BattleConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        Configuration = configuration;
    }

    public void SetResult(BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        LastResult = result;
    }

    /// <summary>Keeps what the players chose, for the next visit of the VS menus.</summary>
    public void RememberChoice(VsMode mode, IReadOnlyList<int> places)
    {
        ArgumentNullException.ThrowIfNull(places);
        if (places.Count != VsBattle.PlaceCount)
            throw new ArgumentException($"There are {places.Count} places instead of {VsBattle.PlaceCount}.", nameof(places));
        LastMode = mode;
        Places = places.ToArray();
    }

    /// <summary>Goes to the arena of a new battle.</summary>
    public void StartBattle(BattleConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (!RequestWorld(BattleArenas.WorldPath(configuration.Arena)))
            return;
        Configuration = configuration;
        LastResult = null;
    }

    /// <summary>Goes to the result screen.</summary>
    public void EndBattle(BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (RequestWorld(GameWorlds.BattleResult))
            LastResult = result;
    }

    /// <summary>Plays the same battle again, in the same arena.</summary>
    public void Rematch() => StartBattle(Configuration);

    public void ReturnToFighterSelect() => RequestWorld(GameWorlds.VsSelect);

    public void ReturnToModeSelect() => RequestWorld(GameWorlds.ModeSelect);

    /// <summary>The world asked for is there: the session accepts the next change.</summary>
    internal void OnWorldLoaded() => _isChangingWorld = false;

    // A world change waits for the next update of the engine. Until the new world is there, a second request (a button pressed
    // twice, both players at once) must not replace the first.
    private bool RequestWorld(string world)
    {
        if (changeWorld is null)
            throw new InvalidOperationException($"The session has no game to go to '{world}' with.");
        if (_isChangingWorld)
            return false;

        changeWorld(world);
        _isChangingWorld = true;
        return true;
    }
}
