namespace DbzLegendsGame.Battle.Hud;

/// <summary>A gameplay mode with a battle to display. <see cref="BattleHudScreen"/> reads it when it opens, so the mode makes its
/// model before.</summary>
public interface IBattleHudSource
{
    BattleHudViewModel Hud { get; }
}
