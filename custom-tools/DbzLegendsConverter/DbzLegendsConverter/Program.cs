namespace DbzLegendsConverter;

public static class Program
{
    public const int ExitOk = 0;
    public const int ExitUsage = 1;
    public const int ExitMissingInput = 2;
    public const int ExitNotImplemented = 3;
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
        try
        {
            titleScreen = TitleScreenSource.Read(inputs.TitleBPath);
            titleConstants = TitleExeConstants.Read(inputs.TitleExePath);
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return ExitInvalidInput;
        }

        Console.WriteLine($"{ConverterInputs.TitleB}: {titleScreen.LoadEntries.Count} load-script entries, {titleScreen.Groups.Count} sprite groups.");
        Console.WriteLine($"{ConverterInputs.TitleExe}: {TitleExeConstants.Table.Count} title screen constants checked.");

        // The title screen generation comes with the next tasks of the change; nothing is written until then.
        Console.Error.WriteLine($"Inputs found in '{inputs.InputDirectory}'; project generation is not implemented yet.");
        return ExitNotImplemented;
    }
}
