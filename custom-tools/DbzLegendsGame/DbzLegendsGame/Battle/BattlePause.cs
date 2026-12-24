using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Mixing;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Menus;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The pause of a battle: it stops the time of the game, its sounds and its music, and opens the screen that lets the player go
/// on. The screen is modal, so the players give no order under it.
/// </summary>
public sealed class BattlePause(World world)
{
    private readonly CutsceneAsset _screen = new()
    {
        Name = "battle-pause", RootAction = new OpenScreenCutsceneActionData { Target = BattlePauseScreen.ScreenName },
    };

    // A battle comes after a screen, of the menus or of the result, whose button can still be held.
    private bool _hasScreenJustClosed = true, _isStartIgnored = true;

    public bool IsPaused { get; private set; }

    private AudioService? Audio => world.Game.AudioSystemComponent?.Service;

    public void Begin()
    {
        if (IsPaused)
            return;
        IsPaused = true;
        world.Game.GameManager.TimeScale = 0;
        Audio?.PauseAllExceptBus(AudioBusNames.Ui);
        world.CutsceneDirector.Play(_screen);
    }

    public void End()
    {
        if (!IsPaused)
            return;
        IsPaused = false;
        _hasScreenJustClosed = _isStartIgnored = true;
        world.Game.GameManager.TimeScale = 1;
        Audio?.ResumeAllExceptBus(AudioBusNames.Ui);
    }

    /// <summary>
    /// Whether a press of START counts. The gamepads are not routed (ADR-0430 of the engine): the press of a gamepad that closes
    /// a modal screen is also a new press for the battle, one frame later. START counts again after a release.
    /// </summary>
    public bool Accepts(bool isStartPressed, bool isStartHeld)
    {
        if (_hasScreenJustClosed)
        {
            _hasScreenJustClosed = false;
            return false;
        }

        _isStartIgnored &= isStartHeld;
        return isStartPressed && !_isStartIgnored;
    }
}
