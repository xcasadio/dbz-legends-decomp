namespace DbzLegendsConverter;

/// <summary>
/// How the button screen comes and goes and how two rows change places, from the constants of SELECT.EXE. Times are in images
/// of the game, one a vertical blank, from the moment the player confirms or cancels; <see cref="OptionsScreenMotion.Seconds"/>
/// turns them into seconds.
/// </summary>
/// <remarks>
/// BuildButtonConfigScreen @ 0x8002C048 slides the values of the options away, then the title, the labels and the rows move
/// together. UnwindButtonConfigScreen @ 0x8002C7BC does the reverse. The gamepad grows and turns all along. A run of
/// PCSX-Redux on 2026-12-23 gave the same places image by image.
/// </remarks>
public sealed class ButtonScreenMotion
{
    private const int FullScale = 0x1000;

    // GsSPRITE.rotate counts 4096 a degree.
    private const float TurnUnit = 4096;

    /// <exception cref="InvalidDataException">The constants do not make a motion the converter can write.</exception>
    public ButtonScreenMotion(SelectExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);

        int moveFrom = constants.Get("buttonBuild.moveFrom");
        int step = constants.GetStep("buttonBuild.step");
        int fast = step + constants.Get("buttonBuild.extraStep");
        int end = constants.Get("buttonBuild.end") - 1;
        int range = end - moveFrom;
        if (fast <= 0 || step < 0 || range <= 0)
            throw new InvalidDataException("SELECT.EXE: the labels of the button screen do not leave.");

        // The images the game shows after the first: the second of the move goes by the small step, the others by the fast one.
        int gameSteps = moveFrom / step + 1 + (range - step) / fast;
        HideFrames = moveFrom / step;
        MoveFrames = range / (float)fast;
        EntranceFrames = HideFrames + MoveFrames;
        if ((range - step) % fast != 0 || constants.Get("buttonLeave.start") != end || constants.Get("buttonLeave.moveFrom") != moveFrom
            || constants.Get("buttonLeave.step") != -step || constants.Get("buttonLeave.extraStep") != step - fast)
        {
            throw new InvalidDataException("SELECT.EXE: the button screen does not leave the way it comes.");
        }

        HeaderDistance = constants.LabelY[2] - constants.Get("buttonHeader.y");
        HeaderFrames = HeaderDistance / (float)-constants.GetStep("buttonBuild.headerStep");
        if (constants.Get("buttonLeave.headerStep") != -constants.Get("buttonBuild.headerStep"))
            throw new InvalidDataException("SELECT.EXE: the header of the button screen does not leave the way it comes.");

        TitleEnd = (int)(constants.GetDouble("buttonBuild.titleEnd", isWhole: true) + constants.GetDouble("buttonBuild.titlePivot", isWhole: true));
        LabelEnd = (int)(constants.GetDouble("buttonBuild.labelEnd", isWhole: true) + constants.GetDouble("buttonBuild.labelPivot", isWhole: true));

        // Eight for each unit of the counter: "sll v1,t0,3" @ 0x8002C66C.
        LabelScale = 1 - 8 * range / (float)FullScale;

        int scaleStart = constants.Get("gamepad.scaleStart");
        int scaleStep = constants.GetStep("gamepad.scaleStep");
        if (constants.Get("gamepad.scaleBelow") != FullScale)
            throw new InvalidDataException("SELECT.EXE: the gamepad of the button screen does not grow to its size.");
        GamepadScaleStart = scaleStart / (float)FullScale;
        GrowFrames = (FullScale - scaleStart) / (float)scaleStep;

        GamepadScaleEnd = 1 + ExitFrames * constants.Get("buttonLeave.scaleStep") / FullScale;
        if (GamepadScaleEnd is < 0 or > 0.05f)
            throw new InvalidDataException("SELECT.EXE: the gamepad of the button screen does not shrink to nothing.");

        // Twice the step an image: "sll v0,t0,1" @ 0x8002C704. The first image is at 0.
        float turn = 2 * gameSteps * constants.Get("gamepad.turnStep") / TurnUnit;
        // 2^14 for each unit of the counter: "sll v0,s6,0xe" @ 0x8002CB94, four degrees.
        ExitTurnMiddle = moveFrom * (1 << 14) / TurnUnit;
        if (Math.Abs(turn - 360) > 0.5f || end * (1 << 14) / TurnUnit != 360)
            throw new InvalidDataException($"SELECT.EXE: the gamepad turns by {turn} degrees, not by a whole turn.");

        SwapFrames = constants.Get("swap.frames");
        SwapDistance = SwapFrames * constants.Get("swap.step");
    }

    /// <summary>How long the values of the options take to leave, and to come back at the end of the exit.</summary>
    public int HideFrames { get; }

    /// <summary>How long the title, the labels and the rows move.</summary>
    public float MoveFrames { get; }

    /// <summary>
    /// When everything is in place, and the caption and the lines show. The move starts when the values are gone, with that of
    /// the header, and the gamepad does its whole turn until its end.
    /// </summary>
    /// <remarks>
    /// The images the game loses on the way come from the order of its code, not from the motion. The title, the labels, the
    /// rows and the header move in one branch (0x8002C320), whose first image shows the counter at 0 and whose second has the
    /// small step, because the fast one is skipped once (0x8002C694). The turn is added after the image (0x8002C76C), one more
    /// image goes by after the loop (0x8002C780), then FUN_80028B38 shows the caption, and the lines after it.
    /// </remarks>
    public float EntranceFrames { get; }

    /// <summary>
    /// How long the exit takes: the move, then the values. Its first image has the small step alone, for the same reason
    /// (0x8002C898, 0x8002CBC4).
    /// </summary>
    public float ExitFrames => EntranceFrames;

    /// <summary>How far the label 操作設定 goes up to become the header, and the time it takes. It starts right after
    /// <see cref="HideFrames"/>, and at once in the exit.</summary>
    public int HeaderDistance { get; }
    public float HeaderFrames { get; }

    /// <summary>The y of the middle of the title, then of the three other labels, once they left the screen, from its centre.</summary>
    public int TitleEnd { get; }
    public int LabelEnd { get; }

    /// <summary>The horizontal scale of the title and of the three other labels once they left the screen.</summary>
    public float LabelScale { get; }

    /// <summary>How long the gamepad takes to grow from <see cref="GamepadScaleStart"/> to its size, 1.</summary>
    public float GrowFrames { get; }
    public float GamepadScaleStart { get; }

    /// <summary>The scale at the end of the exit, close to 0.</summary>
    public float GamepadScaleEnd { get; }

    /// <summary>The angle left when the rows are gone, in degrees: the exit turns back faster before than after.</summary>
    public float ExitTurnMiddle { get; }

    /// <summary>How long a row of an exchange takes to leave, then to come back.</summary>
    public int SwapFrames { get; }
    public int SwapDistance { get; }
}
