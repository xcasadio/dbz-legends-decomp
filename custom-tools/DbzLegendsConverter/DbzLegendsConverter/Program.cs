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
        BattleFlightSource flight;
        FighterAiConstants ai;
        IReadOnlyList<BattleArenaSource> arenas;
        IReadOnlyList<FighterSource> fighters;
        try
        {
            titleScreen = TitleScreenSource.Read(inputs.TitleBPath);
            titleConstants = TitleExeConstants.Read(inputs.TitleExePath);
            // The timeline checks that the constants make whole states, and the Start bit that the exit is on Start;
            // checked here so that nothing is written on refusal.
            TitleScreenTimeline.From(titleConstants);
            TitleScreenUiWriter.StartButton(titleConstants);
            battleConstants = VsExeConstants.Read(inputs.VsExePath);
            flight = BattleFlightSource.Read(inputs);
            ai = FighterAiConstants.Read(inputs.VsExePath);
            inputs.Require(battleConstants.FighterFiles);
            arenas = BattleArenaSource.ReadAll(inputs);
            fighters = FighterSource.ReadAll(inputs, battleConstants);
            // Written with the preview worlds (add-fighter-sprite-conversion, task 3.4); a bad file is refused already.
            FighterSource.ReadShadow(inputs, battleConstants);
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
        Console.WriteLine($"{ConverterInputs.VsExe}: {VsExeConstants.Table.Count + BattleFlightConstants.Table.Count + FighterAiConstants.Table.Count} battle constants checked, {flight.Constants.Fighters.Count} fighter speeds and {ai.Profiles.Count} AI profiles read; {arenas.Count} arenas and {fighters.Count} fighter archives read.");

        string projectFile = ProjectWriter.Write(args[1], titleScreen, titleConstants, arenas, fighters, battleConstants, flight, ai);
        Console.WriteLine($"Project written: {projectFile}");
        return ExitOk;
    }
}
