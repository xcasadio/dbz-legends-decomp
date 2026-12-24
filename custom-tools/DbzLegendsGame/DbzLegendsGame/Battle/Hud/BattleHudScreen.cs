using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.UI;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>
/// The display of a battle: the panels of the fighters, POWER BALANCE and the banner of the longest chain. It shows the model of
/// the current gameplay mode (<see cref="IBattleHudSource"/>) and adds the moves of the panels. The data hold every element at its
/// own size; the class moves and scales them when they are drawn, so nothing is laid out again.
/// </summary>
public sealed class BattleHudScreen : DataDrivenScreen
{
    /// <summary>The name of the screen in the catalog, given by the converter.</summary>
    public const string ScreenName = "battle-hud";

    private readonly List<BattlePanelView> _panels = [];
    private BattleHudViewModel? _model;
    private BattleGaugeView _gauge = null!;
    private BattleRecordView _record = null!;

    /// <summary>What the screen shows. A test sets it before the screen loads.</summary>
    internal BattleHudViewModel Model
    {
        get => _model ??= ModelOf(Game.GameManager.CurrentWorld?.GameplayModeRunner.CurrentMode);
        set => _model = value;
    }

    /// <exception cref="InvalidOperationException">The mode has no battle to display.</exception>
    internal static BattleHudViewModel ModelOf(GameplayMode? mode)
        => mode is IBattleHudSource source
            ? source.Hud ?? throw new InvalidOperationException($"{mode.GetType().Name} opened '{ScreenName}' before it made its model.")
            : throw new InvalidOperationException($"'{ScreenName}' needs a gameplay mode that is an {nameof(IBattleHudSource)}, not {mode?.GetType().Name ?? "none"}.");

    protected override void OnLoaded()
    {
        MGElement Find(string name) => FindControl<MGElement>(name);
        for (int seat = 0; seat < Model.Panels.Count; seat++)
        {
            if (Model.Panels[seat] is { } panel)
                _panels.Add(new BattlePanelView(Find, seat, panel));
            else
                Find(BattleHudElements.Panel(seat)).Visibility = Visibility.Hidden;
        }

        _gauge = new BattleGaugeView(Find, Model.Gauge);
        _record = new BattleRecordView(Find, Model);
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        var seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        foreach (BattlePanelView panel in _panels)
            panel.Update(seconds);
        _gauge.Update(seconds);
        _record.Update(seconds);
    }
}
