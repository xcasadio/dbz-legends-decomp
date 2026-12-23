namespace DbzLegendsConverter;

public static class Program
{
    public const int ExitOk = 0;
    public const int ExitUsage = 1;
    public const int ExitMissingInput = 2;
    public const int ExitInvalidInput = 4;

    public static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: DbzLegendsConverter <extracted disc folder> <output project folder>");
            return ExitUsage;
        }

        ConverterInputs inputs;
        try
        {
            inputs = ConverterInputs.Open(args[0]);
        }
        catch (FileNotFoundException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return ExitMissingInput;
        }

        TitleScreenSource titleScreen;
        TitleExeConstants titleConstants;
        BootExeConstants defaults;
        OptionsScreenSource options;
        MenuMusicSource menuMusic;
        MenuMusicSource resultMusic;
        ModeSelectSource modeSelect;
        VsSelectSource vsSelect;
        VsResultSource vsResult;
        VsExeConstants battleConstants;
        BattleFlightSource flight;
        IReadOnlyList<BattleArenaSource> arenas;
        IReadOnlyList<FighterSource> fighters;
        BattleSoundSource sounds;
        try
        {
            titleScreen = TitleScreenSource.Read(inputs.TitleBPath);
            titleConstants = TitleExeConstants.Read(inputs.TitleExePath);
            // The timeline checks that the constants make whole states, and the Start bit that the exit is on Start;
            // checked here so that nothing is written on refusal.
            TitleScreenTimeline.From(titleConstants);
            TitleScreenUiWriter.StartButton(titleConstants);

            defaults = BootExeConstants.Read(inputs.BootExePath);
            options = OptionsScreenSource.Read(inputs.UsagiBPath, SelectExeConstants.Read(inputs.SelectExePath));
            // Checked here too: both executables together give the rows of the button screens.
            GameInputWriter.ReadRows(options.Constants, defaults);
            menuMusic = MenuMusicSource.Read(inputs.MenuMusicPath);
            resultMusic = MenuMusicSource.Read(inputs.ResultMusicPath);
            modeSelect = ModeSelectSource.Read(inputs.UsagiBPath, options, ModeSelectConstants.Read(inputs.SelectExePath));
            vsSelect = VsSelectSource.Read(inputs.UsagiBPath, options, VsSelectConstants.Read(inputs.SelectExePath));
            vsResult = VsResultSource.Read(inputs.VsExtBPath);

            battleConstants = VsExeConstants.Read(inputs.VsExePath);
            flight = BattleFlightSource.Read(inputs);
            inputs.Require(battleConstants.FighterFiles);
            arenas = BattleArenaSource.ReadAll(inputs);
            fighters = FighterSource.ReadAll(inputs, battleConstants);
            // Written with the preview worlds (add-fighter-sprite-conversion, task 3.4); a bad file is refused already.
            FighterSource.ReadShadow(inputs, battleConstants);
            sounds = BattleSoundSource.Read(inputs);
        }
        catch (FileNotFoundException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return ExitMissingInput;
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return ExitInvalidInput;
        }

        Console.WriteLine($"{ConverterInputs.TitleB}: {titleScreen.LoadEntries.Count} load-script entries, {titleScreen.Groups.Count} sprite groups.");
        Console.WriteLine($"{ConverterInputs.TitleExe}: {TitleExeConstants.Table.Count} title screen constants checked.");
        Console.WriteLine($"{ConverterInputs.VsExe}: {VsExeConstants.Table.Count + BattleFlightConstants.Table.Count} battle constants checked, {flight.Constants.Fighters.Count} fighter speeds read; {arenas.Count} arenas and {fighters.Count} fighter archives read.");
        Console.WriteLine($"{ConverterInputs.VsExe}: {BattleSoundConstants.Table.Count} battle sound constants checked; {sounds.Sounds.Count} sounds and {sounds.Music.Count} sequences read.");
        Console.WriteLine($"{ConverterInputs.UsagiB}: {options.Images.Count} images, {options.Sprites.Count} sprites of the options screens.");
        Console.WriteLine($"{ConverterInputs.UsagiB}: {modeSelect.Images.Count} images, {modeSelect.Sprites.Count} sprites of the mode menu.");
        Console.WriteLine($"{ConverterInputs.UsagiB}: {vsSelect.Images.Count} images, {vsSelect.Sprites.Count} sprites of the VS menus, {vsSelect.Constants.Fighters.Count} fighters to choose.");
        Console.WriteLine($"{ConverterInputs.VsExtB}: {vsResult.Images.Count} images, {vsResult.Sprites.Count} sprites of the result screen.");
        Console.WriteLine($"{ConverterInputs.SelectExe}: {SelectExeConstants.Table.Count + ModeSelectConstants.Table.Count + VsSelectConstants.Table.Count} constants checked.");
        Console.WriteLine($"{ConverterInputs.BootExe}: {BootExeConstants.Table.Count} constants checked.");

        string projectFile = ProjectWriter.Write(args[1], titleScreen, titleConstants, options, defaults, menuMusic, modeSelect,
            arenas, fighters, battleConstants, flight, sounds, vsSelect, resultMusic, vsResult);
        Console.WriteLine($"Project written: {projectFile}");
        return ExitOk;
    }
}
