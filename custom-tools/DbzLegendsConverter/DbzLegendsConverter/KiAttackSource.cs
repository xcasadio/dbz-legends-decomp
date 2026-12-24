using PsxTools;

namespace DbzLegendsConverter;

/// <summary>What the converter reads for the ki blasts and the aura.</summary>
/// <param name="Hands">The hands of the fighters 1 to 38, by number minus one.</param>
/// <param name="EffectPictures">The pictures the parts of <paramref name="Effects"/> come from.</param>
public sealed record KiAttackSource(
    KiAttackConstants Constants, IReadOnlyList<FighterHands> Hands, IReadOnlyList<BattleEffect> Effects, EffectPictures EffectPictures, AuraSource Aura)
{
    /// <exception cref="InvalidDataException">VS.EXE or an archive is not the expected one; the message names it.</exception>
    public static KiAttackSource Read(ConverterInputs inputs, VsExeConstants battleConstants)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(battleConstants);
        KiAttackConstants constants = KiAttackConstants.Read(inputs.VsExePath);
        return new KiAttackSource(
            constants, ReadHands(inputs, battleConstants, constants), BattleEffect.ReadAll(inputs.VsExePath),
            EffectPictureLoader.Read(File.ReadAllBytes(inputs.EffectPicturePath), ConverterInputs.EffectPicture),
            AuraSource.Read(inputs.VsExePath, constants));
    }

    private static FighterHands[] ReadHands(ConverterInputs inputs, VsExeConstants battleConstants, KiAttackConstants constants)
    {
        byte[] vsExe = File.ReadAllBytes(inputs.VsExePath);
        return constants.Fighters.Select(fighter =>
        {
            string file = battleConstants.FighterFiles[fighter.Number - 1];
            FighterArchive archive = FighterArchiveLoader.Read(File.ReadAllBytes(Path.Combine(inputs.InputDirectory, file)), vsExe, file);
            return new FighterHands(
                Hand(archive, constants.LevelSequence, fighter.LevelHand),
                Hand(archive, constants.DownSequence, fighter.DownHand),
                Hand(archive, constants.UpSequence, fighter.UpHand));
        }).ToArray();
    }

    /// <summary>The game adds the pair of the fighter to the corner of the first picture of the shot, seen from the side: the
    /// fighter looks to the right.</summary>
    private static (int Forward, int Height) Hand(FighterArchive archive, int sequence, (int X, int Y) offset)
    {
        const int sideView = 2;
        FighterSpriteGroup group = archive.Group(archive.Sequences[sideView][sequence][0].Group);
        return (group.LocalX - FighterArchiveLoader.LocalOrigin + offset.X, -(group.LocalY - FighterArchiveLoader.LocalOrigin + offset.Y));
    }
}

/// <summary>Where the blasts of a fighter leave from, for a level, a low and a high aim: towards the opponent, and up.</summary>
public readonly record struct FighterHands((int Forward, int Height) Level, (int Forward, int Height) Low, (int Forward, int Height) High);

/// <summary>Writes the assets of the ki blasts and of the aura. The catalog is not saved here: the project writer saves it once.</summary>
public static class KiAttackWriter
{
    /// <param name="stepsPerSecond">The rate of the game, whose values are per step.</param>
    /// <param name="fighterDepthOffset">How much nearer to the camera the fighters are drawn.</param>
    public static void Write(KiAttackSource source, double stepsPerSecond, float fighterDepthOffset)
    {
        float depthOffset = fighterDepthOffset + BattleEffectWriter.CameraOffset;
        ArgumentNullException.ThrowIfNull(source);
        IReadOnlyDictionary<string, Guid> effects = BattleEffectWriter.Write(
            source.Effects, source.EffectPictures, source.Constants.EffectUnitsPerPixel, source.Constants.BlastLifeSteps, stepsPerSecond, depthOffset);
        KiAttackDataWriter.Write(source, KiAttackDataWriter.Assets(effects, AuraWriter.Write(source.Aura)), stepsPerSecond, depthOffset);
    }
}
