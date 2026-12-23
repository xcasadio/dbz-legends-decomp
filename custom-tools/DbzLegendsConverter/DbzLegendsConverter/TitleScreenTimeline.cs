namespace DbzLegendsConverter;

/// <summary>
/// The frame counts of the title screen states, from the constants of TITLE.EXE, and their duration in seconds. The states
/// follow each other with no wait: the frame UpdateTitleScreen @ 0x80021E28 spends on its initialisation, and the one between
/// the last blink and the fade out, only come from the order its code runs in (author decision of 2026-12-23).
/// </summary>
public sealed record TitleScreenTimeline(
    double FramesPerSecond,
    int FadeInFrames,
    int SlideFrames,
    int BlinkPeriodFrames,
    int BlinkCycles,
    int FadeOutFrames)
{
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
        // below the idle limit; the frame that reaches the limit, one after the last toggle, moves to state 4.
        int period = constants.BlinkPeriodFrames;
        int cycles = ExactFrames(constants.IdleLimitFrames - 1, 2 * period, "blink");
        return new TitleScreenTimeline(constants.FramesPerSecond, fadeIn, slide, period, cycles, fadeOut);
    }

    private static int ExactFrames(int distance, int step, string what)
    {
        if (step <= 0 || distance % step != 0)
            throw new InvalidDataException($"The {what} step {step} does not divide its distance {distance}.");

        return distance / step;
    }
}
