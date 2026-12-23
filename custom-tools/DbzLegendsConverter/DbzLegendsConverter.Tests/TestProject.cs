using PsxFormats.Tests;

namespace DbzLegendsConverter.Tests;

/// <summary>The generated project, for the tests of the menus.</summary>
internal static class TestProject
{
    /// <summary>Writes the project from the files of the disc, without the arenas, the fighters and the battle sounds.</summary>
    /// <returns>The path of the project file.</returns>
    public static string WriteMenus(string output)
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!);
        return ProjectWriter.Write(output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            OptionsScreenSource.Read(inputs.UsagiBPath, SelectExeConstants.Read(inputs.SelectExePath)),
            BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath),
            [], [], VsExeConstants.Read(inputs.VsExePath), new BattleFlightSource(BattleFlightConstants.Read(inputs.VsExePath), []));
    }
}
