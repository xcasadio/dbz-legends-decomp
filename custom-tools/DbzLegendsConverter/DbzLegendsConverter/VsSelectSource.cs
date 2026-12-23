using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The images and the sprites of the choice of the VS mode and of the choice of the teams, from the same SUB\USAGI.B as the
/// other menus, cut and placed by the constants of SELECT.EXE. A position is where the sprite stays once it has appeared.
/// </summary>
/// <remarks>The game draws these sprites with no scale at rest, so a rectangle here is the whole width x height of the game.</remarks>
public sealed class VsSelectSource
{
    public const string BackgroundImage = "vs-background-sheet";
    public const string TitleImage = "vs-title-sheet";
    public const string RowsImage = "vs-rows-sheet";
    /// <summary>The panels, the plates, the empty place and 設定終了.</summary>
    public const string TeamImage = "vs-team-sheet";
    public const string StartImage = "vs-start-sheet";
    public const string PortraitsImage = "vs-portraits-sheet";

    /// <summary>The modes from top to bottom.</summary>
    public static readonly IReadOnlyList<string> Modes = new[] { "1p-2p", "1p-com", "com-com" };

    /// <summary>The number of teams, one for each row of places.</summary>
    public const int TeamCount = 2;

    private const int PageSize = 256;
    private const int PortraitsPerLine = 7;
    private const int TexelsPerWord = 4;

    private readonly VsSelectConstants _constants;
    private readonly Point _center;
    private readonly List<OptionsImage> _images = new();
    private readonly List<OptionsSprite> _sprites = new();

    private VsSelectSource(UsagiBImages images, OptionsScreenSource options, VsSelectConstants constants)
    {
        _constants = constants;
        ScreenSize = options.ScreenSize;
        _center = new Point(ScreenSize.X / 2, ScreenSize.Y / 2);
        CheckInput(options.Constants);

        AddImage(BackgroundImage, DecodeBackground(images));
        AddSprite(new OptionsSprite("vs-background", BackgroundImage, new Rectangle(Point.Zero, ScreenSize), Point.Zero));

        AddImage(TitleImage, Decode(images, "title", 0, 0, Get("title.width"), Get("title.height")));
        Add("vs-title", TitleImage, Point.Zero, Size("title"), Get("title.x") - Get("title.pivotX"), Get("title.y") - Get("title.pivotY"));

        AddRows(images);
        AddTeams(images);

        AddImage(StartImage, Decode(images, "sheet", 0, Get("start.v"), Get("start.width"), Get("start.height"), Get("start.clutY")));
        Add("vs-start", StartImage, Point.Zero, Size("start"), -Get("start.pivotX"), Get("start.y"));

        AddPortraits(images, options.Constants);
    }

    public VsSelectConstants Constants => _constants;

    public Point ScreenSize { get; }

    public IReadOnlyList<OptionsImage> Images => _images;

    public IReadOnlyList<OptionsSprite> Sprites => _sprites;

    /// <summary>The number of places of a team; the column after them is 設定終了.</summary>
    public int PlaceCount => Get("portrait.columns");

    /// <summary>The colour level, out of 255, of a row or a place no player is on.</summary>
    public int DimmedLevel => (int)MathF.Round(255f * Get("level.dimmed") / Get("level.selected"));

    public OptionsSprite Sprite(string name) => _sprites.Single(sprite => sprite.Name == name);

    /// <param name="fighter">The number of the fighter, as VS.EXE counts them.</param>
    public static string PortraitName(int fighter) => $"vs-portrait-{fighter:D2}";

    /// <summary>The top-left corner of a place on the screen.</summary>
    /// <param name="team">0 or 1, from top to bottom.</param>
    /// <param name="column">0 to <see cref="PlaceCount"/>, which is 設定終了.</param>
    public Point PlacePosition(int team, int column) => OnScreen(
        (column * 3 << Get("place.shiftX")) + Get("place.left"),
        (team * 7 << Get("place.shiftY")) + Get("place.top") - Get("place.pivotY"));

    /// <summary>The top-left corner of the panel behind a row of places.</summary>
    // The game writes one 8 for the x of both panels and for the y of the second one.
    public Point PanelPosition(int team) => OnScreen(
        Get("panel.x") - Get("panel.pivotX"), team == 0 ? Get("panel.row0Y") : Get("panel.x"));

    /// <summary>The top-left corner of the plate that names who plays a team.</summary>
    public Point PlatePosition(int team) => OnScreen(Get("plate.x"), Get($"plate.row{team}Y"));

    /// <exception cref="InvalidDataException">The file does not have the layout SELECT.EXE describes; the message says where.</exception>
    public static VsSelectSource Read(string usagiBPath, OptionsScreenSource options, VsSelectConstants constants)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(constants);
        return new VsSelectSource(UsagiBLoader.Load(File.ReadAllBytes(usagiBPath), options.Constants.LoadTable), options, constants);
    }

    private void AddRows(UsagiBImages images)
    {
        int count = Get("row.count");
        int step = Get("row.stepV");
        if (count != Modes.Count || step != Get("row.height"))
            throw new InvalidDataException($"SELECT.EXE: the VS mode menu has {count} rows, {step} texels apart, instead of {Modes.Count}, one under the other.");

        int firstV = (byte)Get("row.firstV");
        AddImage(RowsImage, Decode(images, "row", 0, firstV, Get("row.width"), count * step));
        for (int row = 0; row < count; row++)
        {
            Add("vs-row-" + Modes[row], RowsImage, new Point(0, row * step), Size("row"),
                Get("row.x") - Get("row.pivotX"), Get("row.firstY") + row * Get("row.stepY") - Get("row.pivotY"));
        }
    }

    private void AddTeams(UsagiBImages images)
    {
        int top = Get("done.v");
        AddImage(TeamImage, Decode(images, "sheet", 0, top, PageSize, PageSize - top));

        void AddTeamSprite(string name, int u, int v, Point size, Point position)
            => AddSprite(new OptionsSprite(name, TeamImage, new Rectangle(new Point(u, v - top), size), position));

        var place = new Point(Get("place.size"), Get("place.size"));
        AddTeamSprite("vs-panel", 0, Get("panel.v"), Size("panel"), PanelPosition(0));
        AddTeamSprite("vs-plate-1p", Get("plate1P.u"), Get("plate1P.v"), Size("plate"), PlatePosition(0));
        AddTeamSprite("vs-plate-2p", Get("plate1P.u"), Get("plate2P.v"), Size("plate"), PlatePosition(1));
        AddTeamSprite("vs-plate-com", Get("plateCom.u"), Get("plateCom.v"), Size("plate"), PlatePosition(1));
        AddTeamSprite("vs-place-empty", Get("empty.u"), Get("empty.v"), place, PlacePosition(0, 0));
        AddTeamSprite("vs-done", 0, top, new Point(Get("done.width"), place.Y), PlacePosition(0, PlaceCount));
        if (Get("empty.clutX") != Get("sheet.clutX") || Get("empty.clutY") != Get("sheet.clutY"))
            throw new InvalidDataException("SELECT.EXE: the empty place does not have the colours of the panels.");
    }

    // The last entry of USAGI.B stays in RAM: one image a character, uploaded when the player reaches it.
    private void AddPortraits(UsagiBImages images, SelectExeConstants options)
    {
        int size = Get("place.size");
        int byteCount = size * size / 2;
        int count = _constants.Portraits.Count;
        ReadOnlySpan<byte> data = images.GetData(options.LoadTable.Count - 1);
        if (data.Length != count * byteCount)
            throw new InvalidDataException($"USAGI.B: the portraits are {data.Length} bytes, {count} characters need {count * byteCount}.");

        int width = PortraitsPerLine * size;
        int height = (count + PortraitsPerLine - 1) / PortraitsPerLine * size;
        byte[] rgba = new byte[width * height * 4];
        for (int portrait = 0; portrait < count; portrait++)
        {
            (int line, int column) = Math.DivRem(portrait, PortraitsPerLine);
            PsxImageDecoder.RgbaImage image = PsxImageDecoder.DecodeToRgba(
                data.Slice(portrait * byteCount, byteCount), new PsxImageDecoder.PsxImageLayout(size / TexelsPerWord, size), Format(PsxImageDecoder.PsxPixelMode.Bpp4),
                images.GetClut(PsxImageDecoder.PsxPixelMode.Bpp4, Get("portrait.clutX") + (column << Get("portrait.clutShiftX")), Get("portrait.clutY") + line));
            for (int y = 0; y < size; y++)
                Array.Copy(image.Rgba, y * size * 4, rgba, ((line * size + y) * width + column * size) * 4, size * 4);
        }

        AddImage(PortraitsImage, new PsxImageDecoder.RgbaImage(width, height, rgba));
        for (int i = 0; i < count; i++)
        {
            (int line, int column) = Math.DivRem(_constants.Portraits[i], PortraitsPerLine);
            AddSprite(new OptionsSprite(PortraitName(_constants.Fighters[i]), PortraitsImage,
                new Rectangle(column * size, line * size, size, size), PlacePosition(0, 0)));
        }
    }

    // Two halves, each on its own page, that cover the screen exactly.
    private PsxImageDecoder.RgbaImage DecodeBackground(UsagiBImages images)
    {
        int height = Get("background.height");
        int split = Get("background.leftWidth");
        if (_center.X + Get("background.leftX") != 0 || _center.X + Get("background.rightX") != split || split + Get("background.rightWidth") != ScreenSize.X
            || _center.Y + Get("background.y") != 0 || height != ScreenSize.Y)
            throw new InvalidDataException($"SELECT.EXE: the background of the VS menus does not cover the {ScreenSize.X}x{ScreenSize.Y} screen.");

        // Bits 24 and 25 of a GsSPRITE attribute: 0 is 4 bits a pixel, 1 is 8.
        PsxImageDecoder.PsxImageFormat format = Format((PsxImageDecoder.PsxPixelMode)(Get("background.attributeHigh") >> 8 & 3));
        byte[] rgba = new byte[ScreenSize.X * height * 4];
        foreach ((string side, int left) in new[] { ("left", 0), ("right", split) })
        {
            int width = Get($"background.{side}Width");
            PsxImageDecoder.RgbaImage half = images.DecodeSprite(format, Get($"background.{side}TPage"), 0, 0, width, height, 0, Get("background.clutY"));
            for (int y = 0; y < height; y++)
                Array.Copy(half.Rgba, y * width * 4, rgba, (y * ScreenSize.X + left) * 4, width * 4);
        }

        return new PsxImageDecoder.RgbaImage(ScreenSize.X, height, rgba);
    }

    // All the menus have one input mapping, so one repeat and one button that confirms.
    private void CheckInput(SelectExeConstants options)
    {
        foreach (string name in new[] { "input.repeatDelay", "input.repeatDivisor.hi", "input.repeatDivisor.lo", "input.submitMask" })
        {
            if (Get(name) != options.Get(name))
                throw new InvalidDataException($"SELECT.EXE: '{name}' is not the same in the choice of the teams and in the options screen.");
        }
    }

    private PsxImageDecoder.RgbaImage Decode(UsagiBImages images, string page, int u, int v, int width, int height, int? clutY = null)
        => images.DecodeSprite(Format(PsxImageDecoder.PsxPixelMode.Bpp4), Get(page + ".tpage"), u, v, width, height, Get(page + ".clutX"), clutY ?? Get(page + ".clutY"));

    private void AddImage(string name, PsxImageDecoder.RgbaImage pixels) => _images.Add(new OptionsImage(name, pixels));

    private void Add(string name, string image, Point source, Point size, int left, int top)
        => AddSprite(new OptionsSprite(name, image, new Rectangle(source, size), OnScreen(left, top)));

    private void AddSprite(OptionsSprite sprite)
    {
        OptionsScreenSource.CheckSprite(sprite, _images.Single(image => image.Name == sprite.ImageName).Pixels);
        _sprites.Add(sprite);
    }

    private Point Size(string name) => new(Get(name + ".width"), Get(name + ".height"));

    private Point OnScreen(int left, int top) => new(_center.X + left, _center.Y + top);

    private int Get(string name) => _constants.Get(name);

    private static PsxImageDecoder.PsxImageFormat Format(PsxImageDecoder.PsxPixelMode mode) => new(mode, HardwareTransparency: true);
}
