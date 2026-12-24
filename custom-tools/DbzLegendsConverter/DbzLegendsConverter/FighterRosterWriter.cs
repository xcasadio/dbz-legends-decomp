using DbzLegendsGame.Battle;
using DbzLegendsGame.Menus;

namespace DbzLegendsConverter;

/// <summary>Writes the list of the fighters for the choice of the teams, as a typed data document. The catalog is not saved
/// here: the project writer saves it once.</summary>
public static class FighterRosterWriter
{
    public static readonly string RelativePath = Path.Combine(BattleFlightDataWriter.Directory, BattleData.FighterRosterName + ".typeddata");

    /// <summary>The fighters of the list of SELECT.EXE, in its order, then those of VS.EXE that it leaves out.</summary>
    public static FighterRoster Roster(VsSelectConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);
        IEnumerable<int> others = Enumerable.Range(1, VsSelectConstants.FighterCount).Except(constants.Fighters);
        return new FighterRoster
        {
            Fighters = constants.Fighters
                .Select(number => new FighterRosterEntry { Number = number, IsSelectable = true, Portrait = VsSelectSource.PortraitName(number) })
                .Concat(others.Select(number => new FighterRosterEntry { Number = number, IsSelectable = false }))
                .ToArray(),
        };
    }

    public static void Write(VsSelectConstants constants, double stepsPerSecond)
        => BattleFlightDataWriter.Save(RelativePath, BattleData.FighterRosterSchema, Roster(constants), stepsPerSecond, ConverterInputs.SelectExe);
}
