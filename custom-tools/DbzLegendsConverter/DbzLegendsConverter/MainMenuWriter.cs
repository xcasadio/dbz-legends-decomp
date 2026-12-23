using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the world of the menus: black, with a 2D camera and the menu music, which plays as long as the world is there. The
/// mode select menu and the options screen open over it. Its startup cutscene opens the first of them.
/// </summary>
public static class MainMenuWriter
{
    public const string WorldName = "MainMenu";
    public const string WorldRelativePath = WorldName + ".world";
    public const string CutsceneName = "main-menu-start";
    public static readonly string CutsceneRelativePath = Path.Combine("Cutscenes", CutsceneName + ".cutscene");

    /// <param name="firstScreen">The screen the world opens when it starts.</param>
    /// <param name="musicId">The sound asset of the menu music.</param>
    public static void Write(string firstScreen, Guid musicId)
    {
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, Path.GetDirectoryName(CutsceneRelativePath)!));

        // CutsceneAsset and World have no id constructor: their ids change from run to run, like those of the title screen.
        var cutscene = new CutsceneAsset { Name = CutsceneName, RootAction = new OpenScreenCutsceneActionData { Target = firstScreen } };
        EditorAssetWriterService.SaveAsset(CutsceneRelativePath, cutscene);
        EditorAssetCatalogService.Add(cutscene.Id, CutsceneName, CutsceneRelativePath);

        // The camera places the veil of a screen fade, as in the world of the title screen.
        var camera = new Entity(Ids.For("entity:main-menu-camera")) { Name = "camera", RootComponent = new Camera2dComponent { Name = "camera" } };
        var music = new Entity(Ids.For("entity:main-menu-music"))
        {
            Name = "music",
            RootComponent = new SoundEmitterComponent { Name = "music", SoundAssetId = musicId, PlayOnStart = true },
        };
        var world = new World { Name = WorldName, FileName = WorldRelativePath, StartupCutsceneAssetId = cutscene.Id };
        world.EnvironmentSettings.BackgroundColor = Color.Black;
        EditorWorldWriter.SaveWorld(world, new[] { camera, music });
        EditorAssetCatalogService.Add(world.Id, WorldName, WorldRelativePath);
    }
}
