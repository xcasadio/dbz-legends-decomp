namespace DbzLegendsConverter;

/// <summary>The frame counts of the title screen states, from the constants of TITLE.EXE, and their duration in seconds.</summary>
public sealed record TitleScreenTimeline(
    double FramesPerSecond,
    int FadeInFrames,
    int SlideFrames,
    int BlinkPeriodFrames,
    int BlinkCycles,
    int IdleTailFrames,
    int FadeOutFrames)
{
    /// <summary>UpdateTitleScreen state 0 initialises the task and moves to state 1: one update, drawn at fade level 0.</summary>
    public const int InitialisationFrames = 1;

    public float Seconds(int frames) => (float)(frames / FramesPerSecond);

    /// <exception cref="InvalidDataException">A step does not divide its distance, so the state would not end on its target.</exception>
    public static TitleScreenTimeline From(TitleExeConstants constants)
    {
        int fadeIn = ExactFrames(constants.FadeInTarget, constants.FadeInStep, "fade in");
        int slide = ExactFrames(constants.SlideStartOffset, -constants.SlideStep, "slide");
        int bandSlide = ExactFrames(constants.BandStartX, -constants.BandSlideStep, "band slide");
        if (bandSlide != slide)
            throw new InvalidDataException($"The bands slide in {bandSlide} frames and the groups in {slide}; the state needs both together.");

        int fadeOut = ExactFrames(constants.FadeInTarget, -constants.FadeOutStep, "fade out");

        // State 3 counts frames from 1 and toggles PRESS START when the count is a multiple of the period, while the count is
        // below the idle limit; the frame that reaches the limit moves to state 4.
        int period = constants.BlinkPeriodFrames;
        int lastCountBelowLimit = constants.IdleLimitFrames - 1;
        int toggles = lastCountBelowLimit / period;
        if (toggles % 2 != 0)
            throw new InvalidDataException($"PRESS START toggles {toggles} times before the idle limit; an odd count ends it visible.");

        int tail = constants.IdleLimitFrames - toggles * period;
        return new TitleScreenTimeline(constants.FramesPerSecond, fadeIn, slide, period, toggles / 2, tail, fadeOut);
    }

    private static int ExactFrames(int distance, int step, string what)
    {
        if (step <= 0 || distance % step != 0)
            throw new InvalidDataException($"The {what} step {step} does not divide its distance {distance}.");

        return distance / step;
    }
}
