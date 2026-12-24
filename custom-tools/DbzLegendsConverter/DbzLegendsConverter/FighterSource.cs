using PsxTools;

namespace DbzLegendsConverter;

/// <summary>One picture of an animation seen from one view, as stored in the archive.</summary>
/// <param name="Steps">How long it stays, in steps of the game.</param>
public sealed record FighterPicture(int View, FighterFrame Frame, FighterSpriteGroup Group, PsxImageDecoder.RgbaImage Image, int Steps);

/// <summary>One animation: the pictures of each of the five drawn views, from the back (0) to the front (4).</summary>
/// <param name="Loops">False for an animation played once, which stays on its last picture.</param>
public sealed record FighterAnimation(string Name, IReadOnlyList<IReadOnlyList<FighterPicture>> Views, bool Loops = true)
{
    public IReadOnlyList<FighterAnimationEvent> Events { get; init; } = [];
}

/// <summary>Something that happens in an animation, whatever the view.</summary>
/// <param name="Step">When, in steps of the game from the start.</param>
public readonly record struct FighterAnimationEvent(int Step, string Name);

/// <summary>What the converter takes from one fighter archive.</summary>
/// <param name="Code">The file name, in lower case: the names of the fighters are not known.</param>
public sealed record FighterSource(string Code, IReadOnlyList<FighterAnimation> Animations)
{
    public const string IdleOnGround = "idle-ground";
    public const string IdleInAir = "idle-air";

    /// <summary>Reads the archives named in VS.EXE, each one once.</summary>
    /// <param name="scenes">The animations of the super attack scenes, or null for none.</param>
    /// <exception cref="InvalidDataException">An archive cannot be read, or its idle state is not the expected one; the
    /// message names the file.</exception>
    public static IReadOnlyList<FighterSource> ReadAll(ConverterInputs inputs, VsExeConstants constants, SuperSceneAnimations? scenes = null)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(constants);

        byte[] vsExe = File.ReadAllBytes(inputs.VsExePath);
        FighterFlightAnimations.CheckStreams(inputs.VsExePath);
        FighterMeleeStreams.Check(PsxExecutable.Open(inputs.VsExePath), ConverterInputs.VsExe);
        return constants.FighterFiles.Distinct().Select(name => Read(inputs, constants, vsExe, name, scenes?.DefinitionsOf(name) ?? [])).ToArray();
    }

    /// <summary>The shadow of the fighters: black at 50 %, on a transparent background.</summary>
    /// <exception cref="InvalidDataException">The file cannot be read; the message names it.</exception>
    public static PsxImageDecoder.RgbaImage ReadShadow(ConverterInputs inputs, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(constants);

        const byte halfOpaque = 128;
        byte[] numbers = EffectPictureLoader.ReadColorNumbers(File.ReadAllBytes(inputs.EffectPicturePath), ConverterInputs.EffectPicture);
        SpriteGroupPart group = constants.ShadowGroup;
        var rgba = new byte[group.Width * group.Height * 4];
        for (int y = 0; y < group.Height; y++)
        {
            for (int x = 0; x < group.Width; x++)
            {
                // The colour 0 is transparent; VsExeConstants checks that the others are black at 50 %.
                if (numbers[(group.V + y) * EffectPictureLoader.Size + group.U + x] != 0)
                    rgba[(y * group.Width + x) * 4 + 3] = halfOpaque;
            }
        }

        return new PsxImageDecoder.RgbaImage(group.Width, group.Height, rgba);
    }

    /// <summary>Reads every archive, so that a damaged one is named before the scenes play with them.</summary>
    /// <exception cref="InvalidDataException">An archive is not the expected one; the message names it.</exception>
    public static void CheckArchives(ConverterInputs inputs, VsExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(constants);
        byte[] vsExe = File.ReadAllBytes(inputs.VsExePath);
        foreach (string name in constants.FighterFiles.Distinct())
            ReadArchive(inputs, vsExe, name);
    }

    private static FighterArchive ReadArchive(ConverterInputs inputs, byte[] vsExe, string name)
        => FighterArchiveLoader.Read(File.ReadAllBytes(Path.Combine(inputs.InputDirectory, name)), vsExe, name);

    private static FighterSource Read(ConverterInputs inputs, VsExeConstants constants, byte[] vsExe, string name, IReadOnlyList<FighterMeleeAnimations.Definition> scenes)
    {
        FighterArchive archive = ReadArchive(inputs, vsExe, name);
        if (archive.FirstStreamAddress != VsExeConstants.IdleStreamAddress)
            throw new InvalidDataException(
                $"'{name}': its first animation stream is at 0x{archive.FirstStreamAddress:X8}, expected 0x{VsExeConstants.IdleStreamAddress:X8}.");

        return new FighterSource(
            Path.GetFileNameWithoutExtension(name).ToLowerInvariant(),
            [
                ReadIdle(archive, name, IdleOnGround, constants.IdleOnGround),
                ReadIdle(archive, name, IdleInAir, constants.IdleInAir),
                .. FighterFlightAnimations.Read(archive, name),
                .. FighterMeleeAnimations.Read(archive, name),
                .. FighterMeleeAnimations.Read(archive, name, scenes),
            ]);
    }

    private static FighterAnimation ReadIdle(FighterArchive archive, string file, string name, FighterIdle idle)
    {
        var views = new IReadOnlyList<FighterPicture>[FighterArchiveLoader.ViewCount];
        for (int view = 0; view < views.Length; view++)
        {
            views[view] = archive.Sequences[view][idle.Sequence]
                .Select((frame, i) => new FighterPicture(
                    view, frame, archive.Group(frame.Group), archive.DecodeImage(view, frame), archive.Delay(idle.DelayRow, i) + 1))
                .ToArray();

            // The stream starts again after this many steps: the pictures must fill them exactly.
            int steps = views[view].Sum(picture => picture.Steps);
            if (steps != idle.Steps)
                throw new InvalidDataException($"'{file}': '{name}' lasts {steps} steps in view {view}, expected {idle.Steps}.");
        }

        return new FighterAnimation(name, views);
    }
}
