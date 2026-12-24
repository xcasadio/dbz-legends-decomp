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

    private bool _hasJustEnded, _isStartIgnored;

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
        _hasJustEnded = _isStartIgnored = true;
        world.Game.GameManager.TimeScale = 1;
        Audio?.ResumeAllExceptBus(AudioBusNames.Ui);
    }

    /// <summary>
    /// Whether a press of START counts. The one that closed the screen can still be held: the game sees it as a new press once
    /// the inputs come back, one frame later. It counts again after a release.
    /// </summary>
    public bool Accepts(bool isStartPressed, bool isStartHeld)
    {
        if (_hasJustEnded)
        {
            _hasJustEnded = false;
            return false;
        }

        _isStartIgnored &= isStartHeld;
        return isStartPressed && !_isStartIgnored;
    }
}
