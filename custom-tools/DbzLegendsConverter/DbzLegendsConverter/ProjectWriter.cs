using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Configuration.Project;

namespace DbzLegendsConverter;

/// <summary>Writes the whole CasaEngine project: the title screen assets, cutscenes and world, the catalog and the project file.</summary>
public static class ProjectWriter
{
    public const string ProjectName = "DbzLegends";
    public const string ProjectFileName = ProjectName + ".json";

    /// <summary>Converts into <paramref name="outputDirectory"/>; returns the path of the project file.</summary>
    public static string Write(string outputDirectory, TitleScreenSource titleScreen, TitleExeConstants constants)
    {
        string fullOutput = Path.GetFullPath(outputDirectory);
        Directory.CreateDirectory(fullOutput);

        string? previousProjectPath = EngineEnvironment.ProjectPath;
        EngineEnvironment.ProjectPath = fullOutput;
        EditorAssetCatalogService.Clear();
        try
        {
            TitleScreenAssets assets = TitleScreenAssetWriter.Write(titleScreen);
            IReadOnlyList<TitleWorldEntity> layout = TitleScreenWorldWriter.WriteBandAssetsAndLayout(assets, constants);
            TitleScreenCutscenes cutscenes = TitleScreenCutsceneWriter.Write(layout, constants);
            TitleScreenWorld world = TitleScreenWorldWriter.Write(layout, cutscenes.EntranceId);
            EditorAssetCatalogService.Save();

            string projectFile = Path.Combine(fullOutput, ProjectFileName);
            ProjectSettingsHelper.Save(projectFile, new ProjectSettings
            {
                WindowTitle = "Dragon Ball Z Legends",
                ProjectName = ProjectName,
                FirstWorldLoaded = world.RelativePath,
                AllowUserResizing = true,
                IsFixedTimeStep = false,
                IsMouseVisible = true,
                // The PSX display of the title screen, scaled by whole factors to the window.
                VirtualResolution = new VirtualResolutionSettings
                {
                    Width = TitleScreenWorldWriter.ScreenWidth,
                    Height = TitleScreenWorldWriter.ScreenHeight,
                    Mode = VirtualResolutionMode.IntegerFit,
                },
                DebugWidth = TitleScreenWorldWriter.ScreenWidth * 3,
                DebugHeight = TitleScreenWorldWriter.ScreenHeight * 3,
            });

            return projectFile;
        }
        finally
        {
            EngineEnvironment.ProjectPath = previousProjectPath;
        }
    }
}
