using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Engine.Input;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace DbzLegendsConverter;

/// <summary>The cutscenes <see cref="TitleScreenCutsceneWriter.Write"/> wrote.</summary>
public sealed record TitleScreenCutscenes(Guid EntranceId, string EntranceRelativePath, string ExitRelativePath, string InputMappingRelativePath);

/// <summary>
/// Writes the title screen cutscenes with existing actions only, every duration in seconds (design, decision 8): the
/// frame counts of UpdateTitleScreen @ 0x80021E28 are read from <see cref="TitleExeConstants"/> and turned into seconds
/// with the measured frame rate (<see cref="TitleExeConstants.FramesPerSecond"/>).
/// </summary>
public static class TitleScreenCutsceneWriter
{
    public const string CutscenesDirectory = "Cutscenes";
    public const string EntranceName = "TitleScreenEntrance";
    public const string ExitName = "TitleScreenExit";
    public const string InputMappingName = "title-input";
    public const string StartInputName = "start";

    // UpdateTitleScreen state 0 initialises the task and moves to state 1: one update, drawn at fade level 0.
    private const int InitialisationFrames = 1;

    public static TitleScreenCutscenes Write(IReadOnlyList<TitleWorldEntity> layout, TitleExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(constants);

        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, CutscenesDirectory));
        string inputMappingPath = WriteInputMapping(constants);
        TitleScreenTimeline timeline = TitleScreenTimeline.From(constants);

        CutsceneAsset exit = BuildExit(layout, timeline);
        string exitPath = Save(exit, ExitName);

        CutsceneAsset entrance = BuildEntrance(layout, timeline, constants);
        string entrancePath = Save(entrance, EntranceName);

        return new TitleScreenCutscenes(entrance.Id, entrancePath, exitPath, inputMappingPath);
    }

    /// <summary>
    /// State 0 for one frame, state 1 fades in, state 2 slides the logo, the copyright and the bands in, state 3 arms the
    /// exit on Start and blinks PRESS START until the idle limit, state 4 fades out.
    /// </summary>
    public static CutsceneAsset BuildEntrance(IReadOnlyList<TitleWorldEntity> layout, TitleScreenTimeline timeline, TitleExeConstants constants)
    {
        var root = new SequenceCutsceneActionData();

        // The faded groups start black (fade level 0).
        foreach (TitleWorldEntity entity in Faded(layout))
            root.Actions.Add(Tint(entity, Color.Black, 0f));
        root.Actions.Add(Wait(timeline.Seconds(InitialisationFrames)));

        // State 1: fade level 0 -> 0x80 by FadeInStep per frame.
        foreach (TitleWorldEntity entity in Faded(layout))
            root.Actions.Add(Tint(entity, Color.White, timeline.Seconds(timeline.FadeInFrames)));
        root.Actions.Add(Wait(timeline.Seconds(timeline.FadeInFrames)));

        // State 2: the slide. The groups move SlideStep group units per frame (pixels through the projection), the
        // bands BandSlideStep pixels per frame.
        float groupSpeed = Math.Abs(constants.SlideStep) * TitleScreenWorldWriter.GroupProjectionScale * (float)constants.FramesPerSecond;
        float bandSpeed = Math.Abs(constants.BandSlideStep) * (float)constants.FramesPerSecond;
        foreach (TitleWorldEntity entity in layout)
        {
            if (entity.Start == entity.Final)
                continue;

            float speed = entity.Role == TitleEntityRole.Band ? bandSpeed : groupSpeed;
            root.Actions.Add(new MoveSpriteCutsceneActionData { EntityName = entity.Name, X = entity.Final.X, Y = entity.Final.Y, Speed = speed });
        }

        root.Actions.Add(Wait(timeline.Seconds(timeline.SlideFrames)));

        // State 3: Start leaves through the exit cutscene; otherwise PRESS START toggles every BlinkPeriodFrames, hidden
        // first, until the idle limit.
        var exitOnStart = new ExitOnInputCutsceneActionData { Mapping = InputMappingName, NextCutscene = ExitName };
        exitOnStart.Inputs.Add(StartInputName);
        root.Actions.Add(exitOnStart);

        TitleWorldEntity pressStart = layout.Single(entity => entity.Role == TitleEntityRole.PressStart);
        var blink = new RepeatCutsceneActionData { Count = timeline.BlinkCycles };
        blink.Actions.Add(Wait(timeline.Seconds(timeline.BlinkPeriodFrames)));
        blink.Actions.Add(new ShowSpriteCutsceneActionData { EntityName = pressStart.Name });
        blink.Actions.Add(Wait(timeline.Seconds(timeline.BlinkPeriodFrames)));
        blink.Actions.Add(new HideSpriteCutsceneActionData { EntityName = pressStart.Name });
        root.Actions.Add(blink);
        root.Actions.Add(Wait(timeline.Seconds(timeline.IdleTailFrames)));

        // State 4 after the idle limit: the same fade out as the exit on Start.
        AddFadeOut(root, layout, timeline);

        return Validated(new CutsceneAsset { Name = EntranceName, RootAction = root });
    }

    /// <summary>Start pressed in state 3: PRESS START is no longer drawn (state 4 draws it only in state 3), then the fade out.</summary>
    public static CutsceneAsset BuildExit(IReadOnlyList<TitleWorldEntity> layout, TitleScreenTimeline timeline)
    {
        var root = new SequenceCutsceneActionData();
        AddFadeOut(root, layout, timeline);
        return Validated(new CutsceneAsset { Name = ExitName, RootAction = root });
    }

    private static void AddFadeOut(SequenceCutsceneActionData root, IReadOnlyList<TitleWorldEntity> layout, TitleScreenTimeline timeline)
    {
        TitleWorldEntity pressStart = layout.Single(entity => entity.Role == TitleEntityRole.PressStart);
        root.Actions.Add(new HideSpriteCutsceneActionData { EntityName = pressStart.Name });
        foreach (TitleWorldEntity entity in Faded(layout))
            root.Actions.Add(Tint(entity, Color.Black, timeline.Seconds(timeline.FadeOutFrames)));
        root.Actions.Add(Wait(timeline.Seconds(timeline.FadeOutFrames)));
    }

    // The groups drawn at the fade level u2: background, logo, copyright. The bands keep their colour; PRESS START is
    // drawn only in state 3, at the full level.
    private static IEnumerable<TitleWorldEntity> Faded(IReadOnlyList<TitleWorldEntity> layout)
        => layout.Where(entity => entity.Role is TitleEntityRole.Background or TitleEntityRole.Logo or TitleEntityRole.Copyright);

    private static TintSpriteCutsceneActionData Tint(TitleWorldEntity entity, Color color, float duration)
        => new() { EntityName = entity.Name, Color = color, Duration = duration };

    private static WaitCutsceneActionData Wait(float seconds) => new() { Seconds = seconds };

    private static CutsceneAsset Validated(CutsceneAsset asset)
    {
        CutsceneValidationResult result = asset.Validate();
        if (!result.IsValid)
        {
            throw new InvalidOperationException($"Cutscene '{asset.Name}' fails the engine's validation: " +
                string.Join("; ", result.Messages.Select(message => $"{message.Path}: {message.Message}")));
        }

        return asset;
    }

    private static string Save(CutsceneAsset asset, string name)
    {
        // CutsceneAsset has no id constructor: its id changes from run to run (tasks.md, open points).
        string relativePath = Path.Combine(CutscenesDirectory, name + ".cutscene");
        EditorAssetWriterService.SaveAsset(relativePath, asset);
        EditorAssetCatalogService.Add(asset.Id, name, relativePath);
        return relativePath;
    }

    /// <summary>The Start bit of the PSX pad word (docs/tasks/SDK_PAD_INPUT.md, pad mask table: 0x0800 is Start).</summary>
    public const int PadStartBit = 0x800;

    /// <summary>
    /// The gamepad button that leaves the title screen: the bit UpdateTitleScreen tests in the newly pressed buttons
    /// (<see cref="TitleExeConstants.StartButtonMask"/>, 0x80022160) must be the pad's Start bit.
    /// </summary>
    /// <exception cref="InvalidDataException">The executable tests another bit.</exception>
    public static Buttons StartButton(TitleExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);
        if (constants.StartButtonMask != PadStartBit)
            throw new InvalidDataException(
                $"The title screen leaves on pad bit 0x{constants.StartButtonMask:X}, not on Start (0x{PadStartBit:X}); the converter maps only Start.");

        return Buttons.Start;
    }

    /// <summary>
    /// The Start button of the pad (<see cref="StartButton"/>), with Enter as the keyboard alternative.
    /// </summary>
    private static string WriteInputMapping(TitleExeConstants constants)
    {
        var mapping = new ButtonsMapping { Name = InputMappingName };
        mapping.Buttons.Add(new InputMapping
        {
            Name = StartInputName,
            GamePadNumber = PlayerIndex.One,
            ButtonBehavior = ButtonBehaviors.DigitalInput,
            KeyButton = new KeyButton(StartButton(constants)),
            AlternativeKeyButton = new KeyButton(Keys.Enter),
        });

        string relativePath = InputMappingName + ".buttonsMapping";
        EditorAssetWriterService.SaveAsset(relativePath, mapping);
        EditorAssetCatalogService.Add(mapping.Id, InputMappingName, relativePath);
        return relativePath;
    }
}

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
