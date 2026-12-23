using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>What the game keeps from one world to the next: the teams of the battle and how the last one ended.</summary>
/// <param name="defaultConfiguration">The battle to play when no menu chose one.</param>
public sealed class GameSession(BattleConfiguration defaultConfiguration)
{
    public BattleConfiguration Configuration { get; private set; }
        = defaultConfiguration ?? throw new ArgumentNullException(nameof(defaultConfiguration));

    public BattleResult? LastResult { get; private set; }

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
}
