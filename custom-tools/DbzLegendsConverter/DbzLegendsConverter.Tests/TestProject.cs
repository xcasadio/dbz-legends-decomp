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
        VsExeConstants constants = VsExeConstants.Read(inputs.VsExePath);
        return ProjectWriter.Write(output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            modeSelect.Options, BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath), modeSelect,
            [], [], null, constants, new BattleFlightSource(BattleFlightConstants.Read(inputs.VsExePath), []), KiAttackSource.Read(inputs, constants),
            FighterAiConstants.Read(inputs.VsExePath),
            vsSelect: VsSelectSource.Read(inputs.UsagiBPath, modeSelect.Options, VsSelectConstants.Read(inputs.SelectExePath)),
            resultMusic: MenuMusicSource.Read(inputs.ResultMusicPath), vsResult: VsResultSource.Read(inputs.VsExtBPath));
    }
}
