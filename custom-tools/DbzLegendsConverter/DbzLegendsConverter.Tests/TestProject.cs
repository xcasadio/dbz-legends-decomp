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
        ModeSelectSource modeSelect = ModeSelectSourceTests.Read();
        return ProjectWriter.Write(output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            modeSelect.Options, BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath), modeSelect,
            [], [], VsExeConstants.Read(inputs.VsExePath), new BattleFlightSource(BattleFlightConstants.Read(inputs.VsExePath), []),
            FighterAiConstants.Read(inputs.VsExePath));
    }
}
