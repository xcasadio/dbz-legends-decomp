namespace DbzLegendsConverter;

/// <summary>
/// How the mode select menu comes and goes, from the constants of SELECT.EXE. BuildModeMenuScreen @ 0x8002EA8C moves its
/// sprites in loops, one image a vertical blank; this counts the images of these loops, numbered from 0, to tell where each
/// move starts and ends (docs/MODE_SELECT_STUDY.md, 4.1). The screen plays them in seconds. Positions are from the centre
/// of the screen.
/// </summary>
/// <remarks>
/// The game moves by groups of four images: a long step, then three short ones. A move here is even, from the image before its
/// first step to its last step.
/// </remarks>
public sealed class ModeSelectMotion
{
    /// <summary>The images of a step group, and of the slide of the bands by one band.</summary>
    public const int GroupFrames = 4;

    // The game draws each level of the flash on its two frame buffers.
    private const int FlashLevelFrames = 2;

    /// <exception cref="InvalidDataException">The constants do not make a motion the converter can write; the message says why.</exception>
    public ModeSelectMotion(ModeSelectConstants menu, SelectExeConstants options)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(options);

        int fall = menu.Get("wall.y") - menu.Get("wall.aboveY");
        int fallStep = menu.Get("wall.downStep");
        WallDistance = fall;
        BandSpacing = menu.Get("wall.spacing");
        int slide = (GroupFrames - 1) * menu.Get("wall.leftStep") + menu.Get("wall.leftLastStep");
        if (fallStep <= 0 || fall <= 0 || fall % fallStep != 0 || fall != menu.Get("wall.belowY") - menu.Get("wall.y")
            || menu.Get("wall.upStep") != -fallStep || slide != BandSpacing
            || (GroupFrames - 1) * menu.Get("wall.rightStep") + menu.Get("wall.rightLastStep") != -BandSpacing)
            throw new InvalidDataException("SELECT.EXE: the bands of the mode menu do not move by a whole number of steps.");

        WallFrames = fall / fallStep;

        // One image with the bands at their places, one with the band that stays and its neighbours, then the groups.
        MoveStart = WallFrames + 1;
        PlayGroups(menu, options);

        FlashStart = LogoEnd + 1;
        EntranceFrames = FlashStart + FlashFrames(menu);
        WallSlides = (LogoEnd - MoveStart) / GroupFrames;

        // The menu makes way while the options screen comes, then comes back while it goes, one step an image.
        var optionsScreen = new OptionsScreenMotion(options);
        LeaveFrames = optionsScreen.EntranceFrames;
        ReturnFrames = optionsScreen.ExitFrames;
        TitleLeaveDistance = LeaveDistance(menu, "title");
        RowLeaveDistance = LeaveDistance(menu, "row");
        PanelLeaveDistance = LeaveDistance(menu, "panel");
    }

    /// <summary>The image that shows every band of the wall at its place.</summary>
    public int WallFrames { get; }

    /// <summary>How far above or below the screen the bands of the wall start.</summary>
    public int WallDistance { get; }

    /// <summary>The distance from one band to the next one.</summary>
    public int BandSpacing { get; }

    /// <summary>How many times the bands slide by one band under the one that stays.</summary>
    public int WallSlides { get; }

    /// <summary>The image from which the bands, the title, the rows and the panel move.</summary>
    public int MoveStart { get; }

    public int TitleEnd { get; private set; }
    public int TitleEndFrame { get; private set; }
    public int RowEnd { get; private set; }
    public int RowEndFrame { get; private set; }
    public int PanelEnd { get; private set; }
    public int PanelEndFrame { get; private set; }
    public int PortraitEnd { get; private set; }

    /// <summary>The x of the copies the title leaves behind, and the image that first shows each one.</summary>
    public IReadOnlyList<(int X, int Frame)> TitleCopies { get; private set; } = null!;

    /// <summary>The x of the empty plates each row leaves behind, and the image that first shows each one.</summary>
    public IReadOnlyList<(int X, int Frame)> Plates { get; private set; } = null!;

    /// <summary>The y of the copies the panel leaves behind, and the image that first shows each one.</summary>
    public IReadOnlyList<(int Y, int Frame)> PanelCopies { get; private set; } = null!;

    /// <summary>The image before the first one that shows the logo; it moves and shrinks from there.</summary>
    public int LogoStart { get; private set; }

    /// <summary>The image that shows the logo at its place, still too large.</summary>
    public int LogoPlaced { get; private set; }

    /// <summary>The image that shows the logo at its final size.</summary>
    public int LogoEnd { get; private set; }

    /// <summary>How far the logo starts from its place, in x and in y.</summary>
    public int LogoDistance { get; private set; }

    /// <summary>The size of the logo when it starts, over its final size.</summary>
    public float LogoStartScale { get; private set; }

    /// <summary>The copies that follow the logo: copy n is n images late, and the later one is drawn over the others.</summary>
    public int LogoCopyCount { get; private set; }

    /// <summary>The image that turns white, over the menu at rest; the white fades out until the end of the entrance.</summary>
    public int FlashStart { get; }

    /// <summary>The images of the whole entrance; the menu takes the input after them.</summary>
    public int EntranceFrames { get; }

    public int LeaveFrames { get; }
    public int ReturnFrames { get; }

    /// <summary>How far the title goes up when the menu makes way for the options screen: negative, from its place.</summary>
    public int TitleLeaveDistance { get; }

    /// <summary>How far the rows go to the left: negative, from their place.</summary>
    public int RowLeaveDistance { get; }

    /// <summary>How far the panel and its portrait go to the right, from their place.</summary>
    public int PanelLeaveDistance { get; }

    // The game shows the white image at 4/4, 3/4, 2/4 and 1/4 of its light, then takes it away: a fade in four steps. Here it is
    // even, from the full white to nothing, in the same time (author decision of 2026-12-23).
    private static int FlashFrames(ModeSelectConstants menu)
    {
        int[] levels = Enumerable.Range(0, 4).Select(i => menu.Get($"flash.level{i}")).ToArray();
        for (int i = 0; i < levels.Length; i++)
        {
            if (levels[i] * levels.Length != menu.Get("row.selected") * (levels.Length - i))
                throw new InvalidDataException("SELECT.EXE: the flash of the mode menu does not fade out by even steps.");
        }

        return levels.Length * FlashLevelFrames;
    }

    private void PlayGroups(ModeSelectConstants menu, SelectExeConstants options)
    {
        int title = menu.Get("title.startX");
        int row = menu.Get("row.startX");
        int panel = menu.Get("panel.startY");
        int logo = options.Get("logo.startX");
        int logoEnd = options.Get("logo.endX");
        int scale = menu.Get("logo.startScale");

        int plateSpacing = ((1 << menu.Get("plate.shiftX")) - 1) << menu.Get("plate.shiftX2");
        var titleCopies = Enumerable.Range(0, 3).Select(i => (X: menu.Get($"titleCopy.{i}x"), Frame: 0)).ToArray();
        var plates = Enumerable.Range(0, menu.Get("plate.last") + 1)
            .Select(i => (X: menu.Get("plate.baseX") - plateSpacing * (menu.Get("plate.last") - i), Frame: 0)).ToArray();
        var panelCopies = Enumerable.Range(0, 3).Select(i => (Y: menu.Get($"panelCopy.{i}y"), Frame: 0)).ToArray();

        int frame = MoveStart;
        while (scale >= menu.Get("logo.endScale"))
        {
            for (int step = 0; step < GroupFrames; step++)
            {
                frame++;
                bool isLong = step == 0;
                string size = isLong ? "longStep" : "step";
                if (row < menu.Get("row.moveAbove"))
                {
                    if (LogoStart == 0)
                        LogoStart = frame - 1;
                    if (logo < logoEnd)
                    {
                        logo += menu.Get("logo." + size);
                        LogoPlaced = frame;
                    }

                    if (scale >= menu.Get("logo.endScale"))
                    {
                        scale = (int)(scale - menu.GetDouble(isLong ? "logo.longShrink" : "logo.shrink"));
                        LogoEnd = frame;
                    }

                    continue;
                }

                if (title < menu.Get("title.moveBelow"))
                {
                    title += menu.Get("title." + size);
                    TitleEndFrame = frame;
                }

                row += menu.Get("row." + size);
                RowEndFrame = frame;
                if (panel < menu.Get("panel.moveBelow"))
                {
                    panel += menu.Get("panel." + size);
                    PanelEndFrame = frame;
                }

                // What moves leaves a copy at each place it passed, looked at on the long steps only.
                if (isLong)
                {
                    Show(titleCopies, x => x < title, frame);
                    Show(plates, x => row < x, frame);
                    Show(panelCopies, y => y < panel, frame);
                }
            }

            if (frame > 10 * MoveStart)
                throw new InvalidDataException("SELECT.EXE: the entrance of the mode menu does not end.");
        }

        if (LogoEnd != frame || logo != logoEnd || titleCopies.Concat(plates).Concat(panelCopies).Any(copy => copy.Frame == 0))
            throw new InvalidDataException("SELECT.EXE: the entrance of the mode menu does not bring everything to its place.");

        TitleEnd = title;
        RowEnd = row;
        PanelEnd = panel;
        PortraitEnd = menu.Get("portrait.startY") + panel - menu.Get("panel.startY");
        TitleCopies = titleCopies;
        Plates = plates;
        PanelCopies = panelCopies;
        LogoDistance = options.Get("logo.startX") - logoEnd;
        LogoStartScale = menu.Get("logo.startScale") / (float)scale;
        LogoCopyCount = menu.Get("logo.copyCount");
    }

    private static void Show((int Place, int Frame)[] copies, Func<int, bool> isPassed, int frame)
    {
        for (int i = 0; i < copies.Length; i++)
        {
            if (copies[i].Frame == 0 && isPassed(copies[i].Place))
                copies[i].Frame = frame;
        }
    }

    private int LeaveDistance(ModeSelectConstants menu, string part)
    {
        int distance = menu.Get($"leave.{part}Step") * LeaveFrames;
        return distance == -menu.Get($"return.{part}Step") * ReturnFrames
            ? distance
            : throw new InvalidDataException($"SELECT.EXE: the {part} of the mode menu does not come back from where it went.");
    }
}
