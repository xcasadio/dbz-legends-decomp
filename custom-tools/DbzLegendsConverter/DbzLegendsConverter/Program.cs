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
        VsExeConstants battleConstants;
        IReadOnlyList<BattleArenaSource> arenas;
        BattleSoundSource sounds;
        try
        {
            titleScreen = TitleScreenSource.Read(inputs.TitleBPath);
            titleConstants = TitleExeConstants.Read(inputs.TitleExePath);
            // The timeline checks that the constants make whole states, and the Start bit that the exit is on Start;
            // checked here so that nothing is written on refusal.
            TitleScreenTimeline.From(titleConstants);
            TitleScreenUiWriter.StartButton(titleConstants);
            battleConstants = VsExeConstants.Read(inputs.VsExePath);
            arenas = BattleArenaSource.ReadAll(inputs);
            sounds = BattleSoundSource.Read(inputs);
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return ExitInvalidInput;
        }

        Console.WriteLine($"{ConverterInputs.TitleB}: {titleScreen.LoadEntries.Count} load-script entries, {titleScreen.Groups.Count} sprite groups.");
        Console.WriteLine($"{ConverterInputs.TitleExe}: {TitleExeConstants.Table.Count} title screen constants checked.");
        Console.WriteLine($"{ConverterInputs.VsExe}: {VsExeConstants.Table.Count} battle arena constants checked; {arenas.Count} arenas read.");
        Console.WriteLine($"{ConverterInputs.VsExe}: {BattleSoundConstants.Table.Count} battle sound constants checked; {sounds.Sounds.Count} sounds and {sounds.Music.Sequences.Count} sequences read.");

        string projectFile = ProjectWriter.Write(args[1], titleScreen, titleConstants, arenas, battleConstants, sounds);
        Console.WriteLine($"Project written: {projectFile}");
        return ExitOk;
    }
}
