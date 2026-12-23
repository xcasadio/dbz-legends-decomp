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
        OptionsScreenSource options;
        MenuMusicSource menuMusic;
        try
        {
            titleScreen = TitleScreenSource.Read(inputs.TitleBPath);
            titleConstants = TitleExeConstants.Read(inputs.TitleExePath);
            // The timeline checks that the constants make whole states, and the Start bit that the exit is on Start;
            // checked here so that nothing is written on refusal.
            TitleScreenTimeline.From(titleConstants);
            TitleScreenUiWriter.StartButton(titleConstants);

            // The default options are not written yet, only checked: they wait for the engine's user settings.
            BootExeConstants.Read(inputs.BootExePath);
            options = OptionsScreenSource.Read(inputs.UsagiBPath, SelectExeConstants.Read(inputs.SelectExePath));
            menuMusic = MenuMusicSource.Read(inputs.MenuMusicPath);
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return ExitInvalidInput;
        }

        Console.WriteLine($"{ConverterInputs.TitleB}: {titleScreen.LoadEntries.Count} load-script entries, {titleScreen.Groups.Count} sprite groups.");
        Console.WriteLine($"{ConverterInputs.TitleExe}: {TitleExeConstants.Table.Count} title screen constants checked.");

        Console.WriteLine($"{ConverterInputs.UsagiB}: {options.Images.Count} images, {options.Sprites.Count} sprites of the options screens.");
        Console.WriteLine($"{ConverterInputs.SelectExe}: {SelectExeConstants.Table.Count} constants checked.");
        Console.WriteLine($"{ConverterInputs.BootExe}: {BootExeConstants.Table.Count} constants checked.");

        string projectFile = ProjectWriter.Write(args[1], titleScreen, titleConstants, options, menuMusic);
        Console.WriteLine($"Project written: {projectFile}");
        return ExitOk;
    }
}
