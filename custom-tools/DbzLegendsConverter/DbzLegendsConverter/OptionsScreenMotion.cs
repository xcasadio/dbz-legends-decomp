using Microsoft.Xna.Framework.Input;

namespace DbzLegendsConverter;

/// <summary>
/// How the options screen comes and goes, and how its input repeats, from the constants of SELECT.EXE. The game moves the
/// sprites once a frame, one frame a vertical blank (docs/OPTIONS_AND_SAVE_STUDY.md, 1.4); this gives where each move starts
/// and ends and its time in seconds. Offsets are in pixels from the place where the element stays.
/// </summary>
/// <remarks>
/// The title and the labels are numbered 0 (the title) to 4 (the last row). BuildOptionsScreen @ 0x8002B2DC raises them from
/// below, then slides the values in from the left. UnwindOptionsScreen @ 0x8002BCBC is not the reverse: the title falls, the
/// first two rows go up, and the last two jump to the top of the screen, where they hardly move. Their steps are 1.44 and
/// 1.76 in the executable, a tenth of the 14.4 and 17.6 that would make them go up from their place.
/// </remarks>
public sealed class OptionsScreenMotion
{
    private const int FullScale = 0x1000;

    private readonly int _slideDistance;
    private readonly int _slideStep;
    private readonly int _showFrom;
    private readonly int _hideBelow;
    private readonly int _exitSlideStep;

    /// <exception cref="InvalidDataException">The constants do not make a motion the converter can write; the message says why.</exception>
    public OptionsScreenMotion(SelectExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);

        RiseFrames = constants.RiseStepCount;
        EntranceFrames = RiseFrames + constants.SlideDistance / constants.GetStep("entrance.slideStep");
        _slideDistance = constants.SlideDistance;
        _slideStep = constants.Get("entrance.slideStep");
        _showFrom = constants.Get("entrance.showFrom");

        // n runs from 0, and the last image of the rise is in place at full size: the scale grows by this each frame.
        int scaleStart = constants.Get("entrance.scaleStart");
        if (RiseFrames < 2)
            throw new InvalidDataException("SELECT.EXE: the title and the labels of the options screen do not rise.");
        int scaleStep = (FullScale - scaleStart) / (RiseFrames - 1);
        if (scaleStart + scaleStep * (RiseFrames - 1) != FullScale || constants.Get("exit.scaleStart") != scaleStart)
            throw new InvalidDataException("SELECT.EXE: the title and the labels of the options screen do not grow to their full size.");

        // The move starts one step before the first image, so that it has its speed and lasts all its frames.
        double[] riseSteps =
        {
            constants.GetDouble("rise.titleStep", isWhole: false),
            constants.GetDouble("rise.musicStep", isWhole: false),
            constants.GetDouble("rise.difficultyStep", isWhole: false),
            constants.GetDouble("rise.buttonsStep", isWhole: false),
            constants.GetDouble("rise.labelPivot", isWhole: true),
        };
        RiseStart = riseSteps.Select(step => (float)(step * RiseFrames)).ToArray();
        RiseStartScale = (scaleStart - scaleStep) / (float)FullScale;

        // The counter goes down by 4 to 0; n is the counter over 4. The place where the elements stay is n = RiseFrames - 1.
        int counterStep = -constants.GetStep("exit.counterStep");
        ExitFrames = constants.Get("exit.counterStart") / counterStep;
        int fallFrames = (constants.Get("exit.fallBelow") - 1) / counterStep;
        SlideOutFrames = ExitFrames - fallFrames;
        _exitSlideStep = -constants.Get("exit.slideStep");
        _hideBelow = constants.Get("exit.hideBelow");
        if (counterStep <= 0 || _exitSlideStep <= 0 || fallFrames != RiseFrames - 2)
            throw new InvalidDataException("SELECT.EXE: the exit of the options screen does not start from the end of its entrance.");

        SlideOutDistance = SlideOutFrames * _exitSlideStep;
        ExitEndScale = (scaleStart + scaleStep) / (float)FullScale;

        double TitleY(int n) => constants.GetDouble("fall.titleStart", isWhole: true)
            - n * constants.GetDouble("fall.titleStep", isWhole: false) + constants.GetDouble("fall.titlePivot", isWhole: true);
        double labelStart = constants.GetDouble("fall.labelStart", isWhole: true) + constants.GetDouble("fall.labelPivot", isWhole: true);
        double[] labelSteps =
        {
            constants.GetDouble("fall.musicStep", isWhole: true),
            constants.GetDouble("fall.difficultyStep", isWhole: false),
            constants.GetDouble("fall.buttonsStep", isWhole: false),
            constants.GetDouble("fall.saveLoadStep", isWhole: false),
        };
        float[] Offsets(int n) => labelSteps
            .Select((step, row) => (float)(labelStart + n * step - constants.LabelY[row]))
            .Prepend((float)(TitleY(n) - constants.TitleY)).ToArray();
        ExitStart = Offsets(RiseFrames - 1);
        ExitEnd = Offsets(1);

        RepeatDelay = Seconds(constants.Get("input.repeatDelay"));
        // The compiler divides by k with a product by 2^33 / k.
        long divisor = (long)constants.Get("input.repeatDivisor.hi") << 16 | (uint)constants.Get("input.repeatDivisor.lo");
        if (divisor == 0)
            throw new InvalidDataException("SELECT.EXE: a held direction does not repeat.");
        RepeatInterval = Seconds((int)((1L << 33) / divisor + 1));
        SubmitButton = PadButton(constants, "input.submitMask");
        CancelButton = PadButton(constants, "input.cancelMask");
    }

    public int RiseFrames { get; }
    public int EntranceFrames { get; }
    public int SlideOutFrames { get; }
    public int ExitFrames { get; }

    /// <summary>How far to the left the values start; the entrance slides them by this distance after the rise.</summary>
    public int SlideInDistance => _slideDistance;

    /// <summary>How far to the left the exit slides the values.</summary>
    public int SlideOutDistance { get; }

    /// <summary>The vertical offset of the title and of each row when the entrance starts.</summary>
    public IReadOnlyList<float> RiseStart { get; }

    /// <summary>The horizontal scale of the title and of the rows when the entrance starts.</summary>
    public float RiseStartScale { get; }

    /// <summary>The vertical offset of the title and of each row when they start to leave: not 0 for the last two rows.</summary>
    public IReadOnlyList<float> ExitStart { get; }

    /// <summary>The vertical offset of the title and of each row when the exit ends.</summary>
    public IReadOnlyList<float> ExitEnd { get; }

    /// <summary>The horizontal scale of the title and of the rows when the exit ends.</summary>
    public float ExitEndScale { get; }

    public float RepeatDelay { get; }
    public float RepeatInterval { get; }

    /// <summary>Circle.</summary>
    public Buttons SubmitButton { get; }

    /// <summary>Cross.</summary>
    public Buttons CancelButton { get; }

    public static float Seconds(double frames) => (float)(frames / TitleExeConstants.NtscNonInterlacedRefreshHz);

    /// <summary>When the entrance shows a value that stays at <paramref name="x"/> pixels from the centre: once it is on the
    /// screen, under the labels.</summary>
    public double ShowFrame(int x) => RiseFrames + Math.Max(0, (_showFrom - (x - _slideDistance)) / (double)_slideStep);

    /// <summary>When the exit hides a value that stays at <paramref name="x"/> pixels from the centre: at the latest when the
    /// labels leave.</summary>
    public double HideFrame(int x) => Math.Min(SlideOutFrames, (x - _hideBelow) / (double)_exitSlideStep);

    // The pad word of the game (docs/tasks/SDK_PAD_INPUT.md), on the button at the same place of a gamepad.
    private static Buttons PadButton(SelectExeConstants constants, string name) => constants.Get(name) switch
    {
        0x20 => Buttons.B,
        0x40 => Buttons.A,
        int mask => throw new InvalidDataException($"SELECT.EXE: '{name}' is pad bit 0x{mask:X}, neither Circle (0x20) nor Cross (0x40)."),
    };
}
