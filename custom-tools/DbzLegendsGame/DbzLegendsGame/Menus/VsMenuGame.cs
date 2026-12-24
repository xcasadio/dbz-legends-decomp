using CasaEngine.Framework.Application;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Menus;

/// <summary>What the screens of the VS mode ask of the game. A test gives its own.</summary>
public sealed record VsMenuGame
{
    public required GameSession Session { get; init; }

    public required Func<FighterRoster> ReadRoster { get; init; }

    public required Func<TeamSelectSettings> ReadSettings { get; init; }

    public required Func<BattleDifficulty> ReadDifficulty { get; init; }

    public required MenuInput Input { get; init; }

    public required Func<bool> IsSecondGamePadConnected { get; init; }

    /// <summary>Fades the music of the world out, then stops it. The world that comes next starts its own at its own volume.</summary>
    public required Action<float> FadeOutMusic { get; init; }

    /// <summary>Lets the paused battle go on.</summary>
    public required Action ResumeBattle { get; init; }

    public static VsMenuGame Of(CasaEngineGame game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return new VsMenuGame
        {
            Session = BattleData.SessionOf(game),
            ReadRoster = () => BattleData.Load<FighterRoster>(game.AssetContentManager, BattleData.FighterRosterName),
            ReadSettings = () => BattleData.Load<TeamSelectSettings>(game.AssetContentManager, BattleData.TeamSelectSettingsName),
            ReadDifficulty = () => DifficultySetting.Read(GameSettings.UserSettings),
            Input = new MenuInput(game.InputComponent),
            IsSecondGamePadConnected = () => game.InputComponent.GamePadManager.IsGamePadConnected(PlayerIndex.Two),
            FadeOutMusic = seconds =>
            {
                foreach (Entity entity in game.GameManager.CurrentWorld.Entities)
                    (entity.RootComponent as SoundEmitterComponent)?.StopWithFade(seconds);
            },
            ResumeBattle = () => (game.GameManager.CurrentWorld.GameplayModeRunner.CurrentMode as BattleGameplayMode)?.SetPaused(false),
        };
    }
}
