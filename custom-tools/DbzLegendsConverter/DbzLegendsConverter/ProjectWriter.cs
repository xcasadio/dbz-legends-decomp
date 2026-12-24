using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Configuration.Project;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>Writes the whole CasaEngine project: the title screen, the empty world it opens over, the battle arenas, the fighters, the battle sounds, the gameplay assembly, the catalog and the project file.</summary>
public static class ProjectWriter
{
    public const string ProjectName = "DbzLegends";
    public const string ProjectFileName = ProjectName + ".json";
    public const string WorldName = "TitleScreen";
    /// <summary>The project file that opens the default battle at once.</summary>
    public const string BattleTrialName = "battle";

    public const string WorldRelativePath = WorldName + ".world";

    /// <summary>Converts into <paramref name="outputDirectory"/>; returns the path of the project file.</summary>
    /// <param name="fighterShadow">The shadow of the fighters; null leaves out the worlds that show them.</param>
    /// <param name="sounds">The battle sounds; null leaves them out.</param>
    /// <param name="superScenes">The super attack scenes; null leaves them out.</param>
    /// <param name="scenes">The super attack scenes that are shown; the sounds must be there too. Null leaves them out.</param>
    /// <param name="vsSelect">The images of the VS menus; null leaves them out.</param>
    /// <param name="resultMusic">The music of the result screen; null leaves it out.</param>
    /// <param name="vsResult">The images of the result screen; null leaves them out.</param>
    /// <param name="hud">The teams and the display of the battles; null leaves them out.</param>
    /// <param name="melee">The values of the melee; null leaves them out.</param>
    public static string Write(string outputDirectory, TitleScreenSource titleScreen, TitleExeConstants constants,
        OptionsScreenSource options, BootExeConstants defaults, MenuMusicSource menuMusic, ModeSelectSource modeSelect,
        IReadOnlyList<BattleArenaSource> arenas, IReadOnlyList<FighterSource> fighters,
        PsxImageDecoder.RgbaImage? fighterShadow, VsExeConstants battleConstants,
        BattleFlightSource flight, KiAttackSource kiAttacks, FighterAiConstants ai,
        BattleSoundSource? sounds = null, SuperSceneConstants? superScenes = null,
        VsSelectSource? vsSelect = null, MenuMusicSource? resultMusic = null, VsResultSource? vsResult = null,
        BattleHudSource? hud = null, BattleMeleeSource? melee = null, IReadOnlyList<SuperSceneSource>? scenes = null,
        SuperSceneAnimations? sceneAnimations = null)
    {
        string fullOutput = Path.GetFullPath(outputDirectory);
        Directory.CreateDirectory(fullOutput);

        string? previousProjectPath = EngineEnvironment.ProjectPath;
        EngineEnvironment.ProjectPath = fullOutput;
        EditorAssetCatalogService.Clear();
        try
        {
            TitleScreenAssets assets = TitleScreenAssetWriter.Write(titleScreen, constants);
            TitleScreenUiWriter.Write(TitleScreenLayout.WriteBandAssetsAndBuild(assets, constants), constants, MainMenuWriter.WorldRelativePath, options.Motion);
            OptionsAssetWriter.Write(modeSelect, OptionsAssetWriter.Write(options));
            if (vsSelect != null)
                OptionsAssetWriter.Write(vsSelect.Images, vsSelect.Sprites);
            if (vsResult != null)
                OptionsAssetWriter.Write(vsResult.Images, vsResult.Sprites);
            OptionsScreenUiWriter.Write(options, ModeSelectUiWriter.ReturnScreenName);
            OptionsMessages.WriteScreens(options);
            ModeSelectUiWriter.Write(modeSelect, OptionsScreenUiWriter.ScreenName, vsSelect?.Constants);
            Guid menuMusicId = MenuMusicWriter.Write(menuMusic);
            MainMenuWriter.Write(ModeSelectUiWriter.ScreenName, menuMusicId);
            if (vsSelect != null)
            {
                VsModeSelectUiWriter.Write(vsSelect, options);
                VsTeamSelectUiWriter.Write(vsSelect, modeSelect);
                FighterRosterWriter.Write(vsSelect.Constants, battleConstants.FramesPerSecond);
                MainMenuWriter.Write(GameWorlds.VsSelect, "vs-select", VsTeamSelectUiWriter.ScreenName, menuMusicId);
                MainMenuWriter.Write(GameWorlds.ModeSelect, "mode-select", ModeSelectUiWriter.ReturnScreenName, menuMusicId,
                    (ModeSelectUiWriter.RowParameter, ModeSelectUiWriter.VersusRow));
            }

            if (resultMusic != null)
            {
                Guid resultMusicId = MenuMusicWriter.WriteResult(resultMusic);
                if (vsResult != null)
                {
                    BattleResultUiWriter.Write(vsResult, options.ScreenSize);
                    MainMenuWriter.Write(GameWorlds.BattleResult, "battle-result", BattleResultUiWriter.ScreenName, resultMusicId);
                }
            }

            ButtonScreenUiWriter.Write(options, defaults);
            GameInputWriter.Write(options.Constants, defaults, (float)(flight.Constants.DoubleTapSteps / battleConstants.FramesPerSecond),
                battleConstants.FramesPerSecond, options.Motion.SubmitButton, options.Motion.CancelButton);
            PlayerSettingsWriter.Write(defaults);
            WriteEmptyWorld();
            IReadOnlyList<BattleArenaAssets> arenaAssets = BattleArenaWriter.Write(arenas, battleConstants, flight.Constants, hasDisplay: hud is not null);
            FighterWriter.Write(fighters, battleConstants);
            if (fighterShadow is not null)
            {
                FighterWorldWriter.Write(arenaAssets, fighters, fighterShadow, battleConstants, flight.Constants);
                FlightTrialWriter.Write(arenaAssets, fighters, battleConstants, flight.Constants);
                BattleFighterWriter.Write(fighters, battleConstants);
            }

            BattleFlightWriter.Write(flight, battleConstants);
            // In front of the fighters in all their pictures, those of the blows too.
            KiAttackWriter.Write(kiAttacks, battleConstants.FramesPerSecond, FlightTrialWriter.DepthOffset(fighters, FlightTrialWriter.MeleeName, battleConstants));
            if (fighterShadow is not null)
                KiAttackTrialWriter.Write(arenaAssets, battleConstants, flight.Constants);
            FighterAiDataWriter.Write(ai, battleConstants.FramesPerSecond);
            if (melee is not null)
                BattleMeleeDataWriter.Write(melee, battleConstants.FramesPerSecond);
            if (sounds is not null)
                BattleSoundWriter.Write(sounds);
            if (superScenes is not null)
                SuperSceneDataWriter.Write(superScenes, BattleArenaLimits.Places(flight.Constants));
            if (scenes is not null && sceneAnimations is not null)
            {
                SuperSceneWriter.Write(scenes, battleConstants,
                    (sounds?.Sounds ?? []).ToDictionary(sound => sound.Name, sound => SoundAssetWriter.IdOf(sound.Directory, sound.Name)), sceneAnimations);
            }

            if (hud is not null)
            {
                BattleHudWriter.Write(hud, flight.Constants, battleConstants.FramesPerSecond);
                BattlePauseUiWriter.Write(options.ScreenSize);
                BattleHudUiWriter.Write(options.ScreenSize);
                if (arenaAssets.Count > 0)
                    HudTrialWriter.Write(arenaAssets, battleConstants);
            }

            EditorAssetCatalogService.Save();

            GameplayAssembly.CopyTo(fullOutput);

            string projectFile = Path.Combine(fullOutput, ProjectFileName);
            ProjectSettingsHelper.Save(projectFile, Settings(WorldRelativePath, TitleScreenUiWriter.ScreenName));
            if (hud is not null && arenaAssets.Count > 0)
                ProjectSettingsHelper.Save(Path.Combine(fullOutput, HudTrialWriter.Name + ".json"), Settings(HudTrialWriter.WorldPath, ""));
            if (fighterShadow is not null)
            {
                // The same project, opened in a world of its own to try it.
                ProjectSettingsHelper.Save(Path.Combine(fullOutput, KiAttackTrialWriter.Name + ".json"), Settings(KiAttackTrialWriter.WorldPath, ""));
                foreach (string trial in FlightTrialWriter.Names)
                    ProjectSettingsHelper.Save(Path.Combine(fullOutput, trial + ".json"), Settings(FlightTrialWriter.WorldPath(trial), ""));
                ProjectSettingsHelper.Save(Path.Combine(fullOutput, BattleTrialName + ".json"),
                    Settings(BattleArenas.WorldPath(BattleRulesDataWriter.DefaultBattle.Arena), ""));
            }

            return projectFile;

            ProjectSettings Settings(string world, string screen) => new()
            {
                WindowTitle = "Dragon Ball Z Legends",
                ProjectName = ProjectName,
                GameplayDllName = GameplayAssembly.FileName,
                FirstWorldLoaded = world,
                FirstScreenName = screen,
                UIInputMapping = TitleScreenUiWriter.InputMappingName,
                // Both players choose in the menus (author, 2026-12-23).
                UIGamePads = UIGamePadSelection.Of(PlayerIndex.One, PlayerIndex.Two),
                PlayerInputMapping = GameInputWriter.AssetName,
                UserSettings = PlayerSettingsWriter.AssetName,
                AllowUserResizing = true,
                IsFixedTimeStep = false,
                IsMouseVisible = true,
                // The PSX display of the title screen, scaled by whole factors to the window.
                VirtualResolution = new VirtualResolutionSettings
                {
                    Width = constants.DisplayWidth,
                    Height = constants.DisplayHeight,
                    Mode = VirtualResolutionMode.IntegerFit,
                    ScaleUI = true,
                },
                DebugWidth = constants.DisplayWidth * 3,
                DebugHeight = constants.DisplayHeight * 3,
            };
        }
        finally
        {
            EngineEnvironment.ProjectPath = previousProjectPath;
        }
    }

    /// <summary>A black world with a 2D camera, which places the veil of a screen fade (CasaEngine docs, data-driven screens).</summary>
    private static void WriteEmptyWorld()
    {
        // World and Camera2dComponent have no id constructor: their ids change from run to run (tasks.md, open points).
        var camera = new Entity(Ids.For("entity:camera")) { Name = "camera", RootComponent = new Camera2dComponent { Name = "camera" } };
        var world = new World { Name = WorldName, FileName = WorldRelativePath };
        world.EnvironmentSettings.BackgroundColor = Color.Black;
        EditorWorldWriter.SaveWorld(world, new[] { camera });
        EditorAssetCatalogService.Add(world.Id, WorldName, WorldRelativePath);
    }
}
