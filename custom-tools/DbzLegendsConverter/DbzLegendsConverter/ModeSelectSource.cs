using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The images and the sprites of the mode select menu, from the same SUB\USAGI.B as the options screens, cut and placed by
/// the constants of SELECT.EXE. A position is where the sprite stays once the entrance is over. The band and the logo are
/// those of <see cref="OptionsScreenSource"/>, which keeps them on the screen, and the panel is on the same page.
/// </summary>
/// <remarks>The game draws these sprites with no scale, so a rectangle here is the whole width x height of the game.</remarks>
public sealed class ModeSelectSource
{
    public const string SheetImage = "mode-sheet";
    public const string BallImage = "mode-ball-sheet";

    /// <summary>The rows from top to bottom. The fourth one of the game, SPバトル, needs a progression the project does not have.</summary>
    public static readonly IReadOnlyList<string> Rows = new[] { "campaign", "versus", "options" };

    private const int PageSize = 256;

    private readonly ModeSelectConstants _constants;
    private readonly Point _center;
    private readonly List<OptionsImage> _images = new();
    private readonly List<OptionsSprite> _sprites = new();

    private ModeSelectSource(UsagiBImages images, OptionsScreenSource options, ModeSelectConstants constants)
    {
        _constants = constants;
        Options = options;
        _center = new Point(options.ScreenSize.X / 2, options.ScreenSize.Y / 2);
        Motion = new ModeSelectMotion(constants, options.Constants);
        Orbit = new ModeSelectOrbit(constants, options.ScreenSize);
        CheckInput(options.Constants);
        CheckPlaces(options.Constants);
        CheckFlash(images);

        // Title, rows and empty plate: one 4-bit page.
        int sheetWidth = Math.Max(Get("title.width"), Math.Max(Get("row.width"), Get("plate.width")));
        int sheetHeight = Get("plate.v") + Get("plate.height");
        if (sheetWidth > PageSize || sheetHeight > PageSize)
            throw new InvalidDataException($"SELECT.EXE: the rows of the mode menu are not on one page, but on {sheetWidth} x {sheetHeight} texels.");
        _images.Add(new OptionsImage(SheetImage, images.DecodeSprite(
            Format(PsxImageDecoder.PsxPixelMode.Bpp4), Get("sheet.tpage"), 0, 0, sheetWidth, sheetHeight,
            Get("sheet.clutX"), Get("sheet.clutY"))));
        Add("mode-title", SheetImage, 0, 0, "title", Motion.TitleEnd, Get("title.y"));
        for (int row = 0; row < Rows.Count; row++)
            Add("mode-row-" + Rows[row], SheetImage, 0, Get(Rows[row] + ".v"), "row", Motion.RowEnd, Get($"row{row}.y"));
        Add("mode-plate", SheetImage, 0, Get("plate.v"), "plate", Get("plate.baseX"), Get("row0.y"));

        // The game loads one portrait for each step of the campaign; the first one is that of a new game.
        AddPortrait(images, "campaign", 0, 0);
        AddPortrait(images, "versus", 0, Get("versus.portraitV"));
        AddPortrait(images, "options", Get("options.portraitU"), Get("versus.portraitV"));

        Add("mode-panel", OptionsScreenSource.MenuImage, Get("panel.u"), Get("panel.v"), "panel", Get("panel.x"), Motion.PanelEnd);

        AddBalls(images);
    }

    public OptionsScreenSource Options { get; }

    public ModeSelectConstants Constants => _constants;

    public ModeSelectMotion Motion { get; }

    /// <summary>The path of the balls.</summary>
    public ModeSelectOrbit Orbit { get; }

    public IReadOnlyList<OptionsImage> Images => _images;

    public IReadOnlyList<OptionsSprite> Sprites => _sprites;

    /// <summary>The colour level, out of 255, of a row the player is not on.</summary>
    public int DimmedRowLevel => Level("row.dimmed");

    /// <summary>The colour level, out of 255, of the empty plates.</summary>
    public int PlateLevel => Level("plate.level");

    /// <summary>The levels of grey of the flash, out of 255, one after the other.</summary>
    public IReadOnlyList<int> FlashLevels => Enumerable.Range(0, ModeSelectMotion.FlashLevelCount).Select(i => Level($"flash.level{i}")).ToArray();

    /// <summary>A sprite of the menu, or one it shares with the options screen.</summary>
    public OptionsSprite Sprite(string name) => _sprites.SingleOrDefault(sprite => sprite.Name == name) ?? Options.Sprite(name);

    /// <summary>A star at its place from the top-left corner of its ball. The stars share a few images, by their light.</summary>
    /// <param name="ball">From 0; ball n has n + 1 stars.</param>
    public OptionsSprite Star(int ball, int star)
    {
        (int x, int y) = _constants.StarOffset(ball, star);
        int corner = Get("ball.pivot") - Get("star.pivot");
        return Sprite(StarName(_constants.StarV[ball * (ball + 1) / 2 + star])) with { Position = new Point(corner + x, corner + y) };
    }

    /// <exception cref="InvalidDataException">The file does not have the layout SELECT.EXE describes; the message says where.</exception>
    public static ModeSelectSource Read(string usagiBPath, OptionsScreenSource options, ModeSelectConstants constants)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(constants);
        return new ModeSelectSource(UsagiBLoader.Load(File.ReadAllBytes(usagiBPath), options.Constants.LoadTable), options, constants);
    }

    private void AddPortrait(UsagiBImages images, string row, int u, int v)
    {
        string name = "mode-portrait-" + row;
        _images.Add(new OptionsImage(name + "-sheet", images.DecodeSprite(
            Format(PixelMode("portrait.attributeHigh")), Get("portrait.tpage"), u, v, Get("portrait.width"), Get("portrait.height"),
            0, Get(row + ".portraitClutY"))));
        Add(name, name + "-sheet", 0, 0, "portrait", Get("portrait.x"), Motion.PortraitEnd);
    }

    private void AddBalls(UsagiBImages images)
    {
        int top = Get("ball.v");
        _images.Add(new OptionsImage(BallImage, images.DecodeSprite(
            Format(PixelMode("ball.attributeHigh")), Get("ball.tpage"), 0, top, Get("star.u") + Get("star.width"), Get("ball.height"),
            0, Get("ball.clutY"))));

        // The balls have no place of their own: they go around the centre of the screen.
        Add("mode-ball", BallImage, 0, 0, "ball", -Get("ball.pivot"), -Get("ball.pivot"));
        foreach (int v in _constants.StarV.Distinct().Order())
        {
            AddSprite(new OptionsSprite(StarName(v), BallImage,
                new Rectangle(Get("star.u"), v - top, Get("star.width"), Get("star.height")), Point.Zero));
        }
    }

    private string StarName(int v) => $"mode-star-{_constants.StarV.Distinct().Order().ToList().IndexOf(v) + 1}";

    // The two screens have one input mapping, so one repeat and one button that confirms.
    private void CheckInput(SelectExeConstants options)
    {
        foreach (string name in new[] { "input.repeatDelay", "input.repeatDivisor.hi", "input.repeatDivisor.lo", "input.submitMask" })
        {
            if (Get(name) != options.Get(name))
                throw new InvalidDataException($"SELECT.EXE: '{name}' is not the same in the mode menu and in the options screen.");
        }
    }

    // The panel is cut from the image of the band and the logo, and the plates are drawn on the rows.
    private void CheckPlaces(SelectExeConstants options)
    {
        if (Get("panel.tpage") != options.Get("menu.tpage") || Get("panel.clutX") != options.Get("menu.clutX") || Get("panel.clutY") != options.Get("menu.clutY"))
            throw new InvalidDataException("SELECT.EXE: the panel of the mode menu is not in the image of the band.");

        // The first plates the game places are those of a row it never shows.
        for (int row = 0; row < Rows.Count; row++)
        {
            if (Get($"row{row}.y") != Get("plate.firstY") + (row + 1 << Get("plate.shiftY")))
                throw new InvalidDataException($"SELECT.EXE: the empty plates of the mode menu are not on row {row + 1}.");
        }
    }

    // The flash is a stretched image of one colour, white, so the screen needs no image for it.
    private void CheckFlash(UsagiBImages images)
    {
        PsxImageDecoder.RgbaImage flash = images.DecodeSprite(
            Format(PixelMode("flash.attributeHigh")), Get("flash.tpage"), Get("flash.u"), Get("flash.v"), Get("flash.width"), Get("flash.height"),
            Get("flash.clutX"), Get("flash.clutY"));
        const int fullScale = 0x1000;
        var place = new Rectangle(_center.X + Get("flash.x"), _center.Y + Get("flash.y"),
            Get("flash.width") * Get("flash.scaleX") / fullScale, Get("flash.height") * Get("flash.scaleY") / fullScale);
        if (flash.Rgba.Any(value => value != byte.MaxValue) || !place.Contains(new Rectangle(Point.Zero, Options.ScreenSize)))
            throw new InvalidDataException("USAGI.B: the flash of the mode menu is not a white image over the whole screen.");
    }

    private void Add(string name, string image, int u, int v, string size, int left, int top)
        => AddSprite(new OptionsSprite(name, image, new Rectangle(u, v, Get(size + ".width"), Get(size + ".height")),
            new Point(_center.X + left, _center.Y + top)));

    private void AddSprite(OptionsSprite sprite)
    {
        OptionsScreenSource.CheckSprite(sprite, _images.Concat(Options.Images).Single(image => image.Name == sprite.ImageName).Pixels);
        _sprites.Add(sprite);
    }

    private int Get(string name) => _constants.Get(name);

    // A colour of 0x80 leaves the texels as they are.
    private int Level(string name) => (int)MathF.Round(255f * Get(name) / Get("row.selected"));

    private static PsxImageDecoder.PsxImageFormat Format(PsxImageDecoder.PsxPixelMode mode) => new(mode, HardwareTransparency: true);

    // Bits 24 and 25 of a GsSPRITE attribute: 0 is 4 bits a pixel, 1 is 8.
    private PsxImageDecoder.PsxPixelMode PixelMode(string attributeHigh) => (PsxImageDecoder.PsxPixelMode)(Get(attributeHigh) >> 8 & 3);
}
