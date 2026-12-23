namespace DbzLegendsConverter;

/// <summary>What the converter reads for the flight in the arenas, besides the arenas and the fighters themselves.</summary>
public sealed record BattleFlightSource(BattleFlightConstants Constants, IReadOnlyList<BattleArenaCloud> Clouds)
{
    /// <exception cref="InvalidDataException">VS.EXE or an arena file is not the expected one; the message names it.</exception>
    public static BattleFlightSource Read(ConverterInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        BattleFlightConstants constants = BattleFlightConstants.Read(inputs.VsExePath);
        return new BattleFlightSource(constants, BattleArenaCloud.ReadAll(inputs, constants));
    }
}

/// <summary>Writes the assets of the flight. The catalog is not saved here: the project writer saves it once.</summary>
public static class BattleFlightWriter
{
    /// <param name="stepsPerSecond">The rate of the game, whose values are per step.</param>
    public static void Write(BattleFlightSource flight, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(flight);
        BattleArenaCloudWriter.Write(flight.Clouds);
        BattleFlightDataWriter.Write(flight.Constants, stepsPerSecond);
    }
}
