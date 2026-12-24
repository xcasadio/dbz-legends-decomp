using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the worlds of the menus: black, with a 2D camera and a music, which plays as long as the world is there. The menus
/// open over it. Its startup cutscene opens the first of them.
/// </summary>
public static class MainMenuWriter
{
    public const string WorldName = "MainMenu";
    public const string WorldRelativePath = WorldName + ".world";
    public const string CutsceneName = "main-menu-start";
    public static readonly string CutsceneRelativePath = Path.Combine("Cutscenes", CutsceneName + ".cutscene");

    /// <summary>The world the title screen leads to.</summary>
    /// <param name="firstScreen">The screen the world opens when it starts.</param>
    /// <param name="musicId">The sound asset of the menu music.</param>
    public static void Write(string firstScreen, Guid musicId) => Write(WorldRelativePath, "main-menu", firstScreen, musicId);

    /// <param name="worldPath">The file of the world.</param>
    /// <param name="prefix">Starts the names of what goes with the world.</param>
    /// <param name="firstScreen">The screen the world opens when it starts.</param>
    /// <param name="musicId">The sound asset the world plays.</param>
    /// <param name="parameters">What the screen is opened with.</param>
    public static void Write(string worldPath, string prefix, string firstScreen, Guid musicId, params (string Name, string Value)[] parameters)
    {
        string cutsceneName = prefix + "-start";
        string cutscenePath = Path.Combine("Cutscenes", cutsceneName + ".cutscene");
        string worldName = Path.GetFileNameWithoutExtension(worldPath);
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, Path.GetDirectoryName(cutscenePath)!));

        // CutsceneAsset and World have no id constructor: their ids change from run to run, like those of the title screen.
        var open = new OpenScreenCutsceneActionData { Target = firstScreen };
        foreach ((string name, string value) in parameters)
            open.Parameters.Add(name, value);
        var cutscene = new CutsceneAsset { Name = cutsceneName, RootAction = open };
        EditorAssetWriterService.SaveAsset(cutscenePath, cutscene);
        EditorAssetCatalogService.Add(cutscene.Id, cutsceneName, cutscenePath);

        // The camera places the veil of a screen fade, as in the world of the title screen.
        var camera = new Entity(Ids.For($"entity:{prefix}-camera")) { Name = "camera", RootComponent = new Camera2dComponent { Name = "camera" } };
        var music = new Entity(Ids.For($"entity:{prefix}-music"))
        {
            Name = "music",
            RootComponent = new SoundEmitterComponent { Name = "music", SoundAssetId = musicId, PlayOnStart = true },
        };
        var world = new World { Name = worldName, FileName = worldPath, StartupCutsceneAssetId = cutscene.Id };
        world.EnvironmentSettings.BackgroundColor = Color.Black;
        EditorWorldWriter.SaveWorld(world, new[] { camera, music });
        // Assets are found by their name too, and a screen may have the name of the world.
        EditorAssetCatalogService.Add(world.Id, prefix + "-world", worldPath);
    }
}
