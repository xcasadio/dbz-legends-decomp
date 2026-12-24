using DbzLegendsGame.Battle.Contracts;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Menus;

/// <summary>
/// The choice of the two teams (RunVsTeamSelect, SELECT.EXE @ 0x80031E98). <see cref="TeamSelection"/> holds the rules; this
/// class gives it the input of the players, shows its places, and starts the battle once the departure has played.
/// </summary>
public sealed class VsTeamSelectScreen : VsMenuScreen
{
    // The names the converter gives.
    public const string BackCommand = "Back";
    public const string StartCommand = "Start";
    public const string EmptySprite = "vs-place-empty";
    public const string Player1PlateSprite = "vs-plate-1p";
    public const string Player2PlateSprite = "vs-plate-2p";
    public const string AiPlateSprite = "vs-plate-com";

    private const int TeamSize = BattleConfiguration.MaximumTeamSize;

    private static readonly BattleSide[] Sides = [BattleSide.Team1, BattleSide.Team2];

    private readonly MGImage[] _panels = new MGImage[2];
    private readonly MGImage[] _plates = new MGImage[2];
    private readonly MGImage[] _done = new MGImage[2];
    private readonly MGImage[] _places = new MGImage[VsBattle.PlaceCount];
    private FighterRoster _roster = null!;
    private TeamSelectSettings _settings = null!;
    private TeamSelection _selection = null!;
    private VsMode _mode;
    private Color _dimmed;
    private bool _isLeaving;
    private bool _isDeparting;
    private bool _isMusicFading;
    private bool _isBattleAsked;
    private double _departureSeconds;

    internal TeamSelection Selection => _selection;

    /// <param name="team">0 or 1, from top to bottom.</param>
    public static string PanelElement(int team) => $"panel{team}";

    public static string PlateElement(int team) => $"plate{team}";

    public static string DoneElement(int team) => $"done{team}";

    /// <param name="place">From 0, one team after the other.</param>
    public static string PlaceElement(int place) => $"place{place}";

    protected override void OnLoaded()
    {
        _roster = Menu.ReadRoster();
        _settings = Menu.ReadSettings();
        _dimmed = new Color(_settings.DimmedLevel, _settings.DimmedLevel, _settings.DimmedLevel);
        // Only a screen opened without the choice of the mode has none.
        _mode = Menu.Session.LastMode ?? VsMode.PlayerVsAi;
        _selection = new TeamSelection(_mode, _roster.SelectableNumbers(),
            new HeldRepeat(_settings.RepeatDelaySeconds, _settings.RepeatIntervalSeconds), Menu.Session.Places);

        for (int team = 0; team < Sides.Length; team++)
        {
            _panels[team] = FindControl<MGImage>(PanelElement(team));
            _plates[team] = FindControl<MGImage>(PlateElement(team));
            _done[team] = FindControl<MGImage>(DoneElement(team));
            _plates[team].SourceName = _mode.ControllerOf(Sides[team]) switch
            {
                BattleController.Player1 => Player1PlateSprite,
                BattleController.Player2 => Player2PlateSprite,
                _ => AiPlateSprite,
            };
        }

        for (int place = 0; place < _places.Length; place++)
            _places[place] = FindControl<MGImage>(PlaceElement(place));
        ShowSelection();
    }

    public override void Update(GameTime gameTime)
    {
        double seconds = gameTime.ElapsedGameTime.TotalSeconds;
        base.Update(gameTime);
        if (_isDeparting)
            Depart(seconds);
        else if (!_isLeaving && !IsCommandSuspended)
            Choose(seconds);
    }

    private void Choose(double seconds)
    {
        (TeamSelectionInput player1, TeamSelectionInput player2) = Menu.Input.Read(_mode);
        _selection.Update(player1, player2, seconds);
        ShowSelection();
        if (_selection.State == TeamSelectionState.Choosing)
            return;

        // The places are kept for the next visit, whichever way the players leave.
        Menu.Session.RememberChoice(_mode, _selection.Places);
        if (_selection.State == TeamSelectionState.Cancelled)
            _isLeaving = TryRunCommand(BackCommand);
        else
            _isDeparting = TryRunCommand(StartCommand);
    }

    // The command begins at the update after the one that asked for it, and its time counts from there.
    private void Depart(double seconds)
    {
        if (IsCommandSuspended)
        {
            if (!_isMusicFading && _departureSeconds >= _settings.MusicFadeDelaySeconds)
            {
                _isMusicFading = true;
                Menu.FadeOutMusic((float)_settings.MusicFadeSeconds);
            }

            _departureSeconds += seconds;
        }
        else if (!_isBattleAsked)
        {
            _isBattleAsked = true;
            Menu.Session.StartBattle(VsBattle.Create(_mode, _selection.Places, Menu.ReadDifficulty(), Random.Shared));
        }
    }

    // The properties raise events: they are written only when they change.
    private void ShowSelection()
    {
        for (int team = 0; team < Sides.Length; team++)
        {
            bool isActive = _selection.IsActive(Sides[team]);
            int cursor = _selection.CursorOf(Sides[team]);
            Light(_panels[team], isActive);
            Light(_plates[team], isActive);
            Light(_done[team], isActive && cursor == TeamSelection.ConfirmColumn);
            for (int column = 0; column < TeamSize; column++)
            {
                int place = team * TeamSize + column;
                int fighter = _selection.Places[place];
                Light(_places[place], isActive && cursor == column);
                string sprite = fighter == TeamSelection.Empty ? EmptySprite : _roster.PortraitOf(fighter);
                if (_places[place].SourceName != sprite)
                    _places[place].SourceName = sprite;
            }
        }
    }

    private void Light(MGImage image, bool isLit)
    {
        Color color = isLit ? Color.White : _dimmed;
        if (image.TextureColor != color)
            image.TextureColor = color;
    }
}
