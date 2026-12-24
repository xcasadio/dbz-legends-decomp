using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Mixing;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Menus;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The pause of a battle: it stops the time of the game, its sounds and its music, and opens the screen that lets the player go
/// on. The screen reads the players itself: the battle does not, even their gamepads, which a modal screen leaves to it.
/// </summary>
public sealed class BattlePause(World world, IReadOnlyList<BattlePad> pads)
{
    private readonly CutsceneAsset _screen = new()
    {
        Name = "battle-pause", RootAction = new OpenScreenCutsceneActionData { Target = BattlePauseScreen.ScreenName },
    };

    public bool IsPaused { get; private set; }

    private AudioService? Audio => world.Game.AudioSystemComponent?.Service;

    public void Begin()
    {
        if (IsPaused)
            return;
        IsPaused = true;
        SetPadsEnabled(false);
        world.Game.GameManager.TimeScale = 0;
        Audio?.PauseAllExceptBus(AudioBusNames.Ui);
        world.CutsceneDirector.Play(_screen);
    }

    public void End()
    {
        if (!IsPaused)
            return;
        IsPaused = false;
        SetPadsEnabled(true);
        world.Game.GameManager.TimeScale = 1;
        Audio?.ResumeAllExceptBus(AudioBusNames.Ui);
    }

    private void SetPadsEnabled(bool isEnabled)
    {
        foreach (BattlePad pad in pads)
            pad.SetEnabled(isEnabled);
    }
}
