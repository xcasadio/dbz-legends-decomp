using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>An image of the options screens: the file name of its texture and its pixels.</summary>
public sealed record OptionsImage(string Name, PsxImageDecoder.RgbaImage Pixels);

/// <summary>
/// A sprite of the options screens: a rectangle of an image, and where its top-left corner is on the 320x240 screen once
/// the entrance is over. The position of an action is the one it has in the first row of the button screen.
/// </summary>
public sealed record OptionsSprite(string Name, string ImageName, Rectangle Source, Point Position);

/// <summary>
/// The images and the sprites of the options screen, of the button screen and of the save messages: the pixels of
/// SUB\USAGI.B (<see cref="UsagiBLoader"/>), cut and placed by the constants of SELECT.EXE.
/// </summary>
/// <remarks>
/// GsSortSprite draws a sprite with no scale and no rotation texel for texel, so a rectangle here is the whole
/// width x height of the game. It is not the rule of the title screen, whose sprites are always quads.
/// The gamepad and the logo, which the game leaves scaled, lose their last column and row there; they are whole here
/// (design of add-options-menu-and-saves, decision 15).
/// </remarks>
public sealed class OptionsScreenSource
{
    public const string BackgroundImage = "options-background-sheet";
    /// <summary>The page of the band and the logo of the mode menu.</summary>
    public const string MenuImage = "menu-sheet";
    public const string SheetImage = "options-sheet";
    public const string MessagesImage = "options-messages";
    public const string GamepadImage = "options-gamepad";
    public const string DefaultsImage = "options-defaults-label";

    /// <summary>The names of the actions, by the row of their image in the sheet (docs/OPTIONS_AND_SAVE_STUDY.md, 2.3).</summary>
    public static readonly IReadOnlyList<string> ActionNames = new[]
    {
        "distance",             // 間合
        "chase",                // 追尾
        "ranged-attack",        // 遠距離攻撃
        "guard",                // 防御
        "close-attack",         // 近距離攻撃
        "target-next",          // 目標セレクト(正)
        "charge",               // 気溜め
        "target-previous",      // 目標セレクト(逆)
        "character-next",       // PCセレクト(正)
        "character-previous",   // PCセレクト(逆)
        "change-view",          // 画面切り換え
    };

    private const int PageSize = 256;
    private static readonly string[] LabelRows = { "music", "difficulty", "buttons", "saveLoad" };

    private readonly SelectExeConstants _constants;
    private readonly Point _center;
    private readonly List<OptionsSprite> _sprites = new();

    private OptionsScreenSource(UsagiBImages images, SelectExeConstants constants)
    {
        _constants = constants;
        ScreenSize = new Point(Get("display.width"), Get("display.height"));
        _center = new Point(ScreenSize.X / 2, ScreenSize.Y / 2);
        Motion = new OptionsScreenMotion(constants);
        ButtonMotion = new ButtonScreenMotion(constants);
        // Bit 30 of a GsBOXF attribute makes it semi-transparent, and bits 28 and 29 say how: 0 is half the box and half the screen.
        MessageVeilOpacity = Get("message.veilAttributeHigh") == 0x4000
            ? 0.5f
            : throw new InvalidDataException("SELECT.EXE: the box behind a message is not half transparent.");

        int sheetWidth = PageSize;
        int messagesHeight = PageSize - constants.Get("message.vOffset");
        PsxImageDecoder.RgbaImage sheet = images.DecodeSprite(
            Format(PsxImageDecoder.PsxPixelMode.Bpp4), constants.Get("sheet.tpage"), 0, 0, sheetWidth, PageSize,
            constants.Get("sheet.clutX"), constants.Get("sheet.clutY"));
        Images = new[]
        {
            new OptionsImage(BackgroundImage, DecodeBackground(images, ScreenSize)),
            new OptionsImage(MenuImage, images.DecodeSprite(
                Format(PixelMode("menu.attributeHigh")), constants.Get("menu.tpage"), 0, 0, PageSize, constants.Get("menu.height"),
                constants.Get("menu.clutX"), constants.Get("menu.clutY"))),
            new OptionsImage(SheetImage, sheet),
            new OptionsImage(MessagesImage, images.DecodeSprite(
                Format(PsxImageDecoder.PsxPixelMode.Bpp4), constants.Get("message.tpage"), 0, constants.Get("message.vOffset"),
                sheetWidth, messagesHeight, constants.Get("message.clutX"), constants.Get("message.clutY"))),
            new OptionsImage(GamepadImage, images.DecodeSprite(
                Format(PixelMode("gamepad.attributeHigh")), constants.Get("gamepad.tpage"), 0, constants.Get("gamepad.v"),
                constants.Get("gamepad.width"), constants.Get("gamepad.height"),
                constants.Get("gamepad.clutX"), constants.Get("gamepad.clutY"))),
            new OptionsImage(DefaultsImage, DefaultsLabel.Build(sheet, Get("label.u"), Get("label.buttonsV"),
                LabelRows.Select(row => Get($"label.{row}V")).ToArray(), Get("label.width"), RowHeight)),
        };

        _sprites.Add(new OptionsSprite("options-background", BackgroundImage, new Rectangle(Point.Zero, ScreenSize), Point.Zero));
        AddModeMenu();
        AddTitleAndLabels();
        AddValueBoxes();
        AddChosenValues();
        AddButtonScreen();
        AddMessages();
        CheckSprites();
    }

    /// <summary>What the images are cut and placed by.</summary>
    public SelectExeConstants Constants => _constants;

    public Point ScreenSize { get; }

    public OptionsScreenMotion Motion { get; }

    /// <summary>The colour level, out of 255, of the label of a row the player is not on: 0x40 over the neutral 0x80.</summary>
    public int DimmedLabelLevel => (int)MathF.Round(255f * Get("label.dimmed") / Get("label.selected"));

    public ButtonScreenMotion ButtonMotion { get; }

    /// <summary>How much the box behind a message darkens the screen.</summary>
    public float MessageVeilOpacity { get; }

    public IReadOnlyList<OptionsImage> Images { get; }

    public IReadOnlyList<OptionsSprite> Sprites => _sprites;

    public OptionsSprite Sprite(string name) => _sprites.Single(sprite => sprite.Name == name);

    /// <exception cref="InvalidDataException">The file does not have the layout SELECT.EXE describes, or a sprite is
    /// outside its image; the message says which.</exception>
    public static OptionsScreenSource Read(string usagiBPath, SelectExeConstants constants)
        => new(UsagiBLoader.Load(File.ReadAllBytes(usagiBPath), constants.LoadTable), constants);

    // The two halves cover 512 pixels; the screen shows the left one and the start of the right one.
    private PsxImageDecoder.RgbaImage DecodeBackground(UsagiBImages images, Point screenSize)
    {
        byte[] rgba = new byte[screenSize.X * screenSize.Y * 4];
        foreach (string side in new[] { "left", "right" })
        {
            int left = _center.X + _constants.Get($"background.{side}X");
            int width = Math.Min(_constants.Get("background.width"), screenSize.X - left);
            int height = _constants.Get("background.height");
            if (left < 0 || width <= 0 || height != screenSize.Y || _center.Y + _constants.Get("background.y") != 0)
                throw new InvalidDataException($"The {side} half of the options background does not fit the {screenSize.X}x{screenSize.Y} screen.");

            PsxImageDecoder.RgbaImage half = images.DecodeSprite(
                Format(PixelMode("background.attributeHigh")), _constants.Get($"background.{side}TPage"), 0, 0, width, height,
                0, _constants.Get("background.clutY"));
            for (int y = 0; y < height; y++)
                Array.Copy(half.Rgba, y * width * 4, rgba, (y * screenSize.X + left) * 4, width * 4);
        }

        return new PsxImageDecoder.RgbaImage(screenSize.X, screenSize.Y, rgba);
    }

    // BuildOptionsScreen clears the sprites 1 to 0x13 only, and moves the band to sprite 0x3B: the logo and the band of the
    // mode menu stay where they are.
    private void AddModeMenu()
    {
        _sprites.Add(new OptionsSprite("menu-band", MenuImage,
            new Rectangle(Get("band.u"), 0, Get("band.width"), Get("menu.height")), OnScreen(Get("band.x"), -Get("menu.height") / 2)));
        int logoY = Get("logo.startY") + Get("logo.endX") - Get("logo.startX");
        _sprites.Add(new OptionsSprite("menu-logo", MenuImage,
            new Rectangle(Get("logo.u"), Get("logo.v"), Get("logo.width"), Get("logo.height")),
            OnScreen(Get("logo.endX") - Get("logo.pivotX"), logoY - Get("logo.pivotY"))));
    }

    private void AddTitleAndLabels()
    {
        AddSheet("options-title", 0, 0, Get("title.width"), Get("title.height"),
            Get("title.x") - Get("title.pivotX"), _constants.TitleY - Get("title.pivotY"));

        for (int row = 0; row < LabelRows.Length; row++)
        {
            AddSheet($"options-label-{FileName(LabelRows[row])}", Get("label.u"), Get($"label.{LabelRows[row]}V"), Get("label.width"), RowHeight,
                Get("label.x") - Get("label.pivotX"), _constants.LabelY[row] - Get("label.pivotY"));
        }
    }

    private void AddValueBoxes()
    {
        AddBox("stereo", 0, Get("stereo.v"), Get("musicValue.width"), Get("musicValue.y"));
        AddBox("mono", 0, Get("mono.v"), Get("musicValue.width"), Get("musicValue.y"));
        foreach (string difficulty in new[] { "normal", "super", "potara" })
            AddBox(difficulty, Get("difficultyValue.u"), Get($"{difficulty}.v"), Get($"{difficulty}.width"), Get("difficultyValue.y"));
        foreach (string player in new[] { "player1", "player2" })
            AddBox(player, Get("playerValue.u"), Get($"{player}.v"), Get("playerValue.width"), Get("playerValue.y"));
        AddBox("save", Get("saveLoadValue.u"), 0, Get("saveLoadValue.width"), Get("saveLoadValue.y"));
        AddBox("load", Get("saveLoadValue.u"), Get("load.v"), Get("saveLoadValue.width"), Get("saveLoadValue.y"));
    }

    private void AddChosenValues()
    {
        AddChoice("stereo", Get("musicChoice.u"), Get("stereoChoice.v"), Get("musicChoice.width"), Get("stereoChoice.x"), Get("musicValue.y"));
        AddChoice("mono", Get("musicChoice.u"), Get("monoChoice.v"), Get("musicChoice.width"), Get("monoChoice.x"), Get("musicValue.y"));

        // v is the first row plus the difficulty times 16: "sll v1,v1,4" @ 0x80031B40.
        string[] difficulties = { "normal", "super", "potara" };
        for (int i = 0; i < difficulties.Length; i++)
        {
            AddChoice(difficulties[i], _constants.DifficultyChoiceU[i], Get("difficultyChoice.v") + i * RowHeight,
                _constants.DifficultyChoiceWidth[i], _constants.DifficultyChoiceX[i], Get("difficultyValue.y"));
        }

        // u is the player times 32, the width of the image: "sll v0,a1,5" @ 0x80031B7C.
        AddChoice("player1", 0, Get("playerChoice.v"), Get("playerChoice.width"), Get("player1Choice.x"), Get("playerValue.y"));
        AddChoice("player2", Get("playerChoice.width"), Get("playerChoice.v"), Get("playerChoice.width"), Get("player2Choice.x"), Get("playerValue.y"));

        // v is 0 or 16: "sll v0,v1,4" @ 0x80031B8C.
        AddChoice("save", Get("saveLoadChoice.u"), 0, Get("saveLoadChoice.width"), Get("saveChoice.x"), Get("saveLoadValue.y"));
        AddChoice("load", Get("saveLoadChoice.u"), RowHeight, Get("saveLoadChoice.width"), Get("loadChoice.x"), Get("saveLoadValue.y"));
    }

    private void AddButtonScreen()
    {
        // The label of the row 操作設定 becomes the header.
        OptionsSprite label = Sprite("options-label-buttons");
        _sprites.Add(label with { Name = "buttons-header", Position = OnScreen(Get("label.x") - Get("label.pivotX"), Get("buttonHeader.y") - Get("label.pivotY")) });

        for (int player = 0; player < 2; player++)
        {
            AddSheet($"buttons-player{player + 1}", Get("buttonPlayer.u"), Get("buttonPlayer.firstV") + player * RowHeight,
                Get("buttonPlayer.width"), RowHeight, Get("buttonPlayer.x"), Get("buttonPlayer.y"));
        }

        for (int action = 0; action < ActionNames.Count; action++)
        {
            AddSheet($"button-action-{ActionNames[action]}", 0, Get("buttonRow.firstActionV") + action * RowHeight,
                Get("buttonRow.width"), RowHeight,
                Get("buttonRow.x") - Get("buttonRow.pivotX"), _constants.ButtonRowY(0) - Get("buttonRow.pivotY"));
        }

        // The row the game does not have, under its 11 rows.
        _sprites.Add(new OptionsSprite("buttons-defaults", DefaultsImage, new Rectangle(0, 0, Get("label.width"), RowHeight),
            OnScreen(Get("buttonRow.x") - Get("buttonRow.pivotX"), _constants.ButtonRowY(ActionNames.Count) - Get("buttonRow.pivotY"))));

        _sprites.Add(new OptionsSprite("buttons-gamepad", GamepadImage,
            new Rectangle(0, 0, Get("gamepad.width"), Get("gamepad.height")),
            OnScreen(Get("gamepad.x") - Get("gamepad.pivotX"), Get("gamepad.y") - Get("gamepad.pivotY"))));
    }

    private void AddMessages()
    {
        AddMessage("message-saving", 0, 0, Get("busy.savingWidth"), Get("busy.x"), Get("busy.y"));
        AddMessage("message-loading", 0, Get("busy.loadingV"), Get("busy.loadingWidth"), Get("busy.x"), Get("busy.y"));

        AddMessage("message-no-file-1", Get("noFile.0.u"), 0, Get("noFile.0.width"), Get("noFile.0.x"), Get("noFile.0.y"));
        AddMessage("message-no-file-2", Get("noFile.0.u"), Get("noFile.1.v"), Get("noFile.1.width"), Get("noFile.1.x"), Get("noFile.1.y"));

        AddMessage("message-failed-save", 0, 0, Get("failed.0.width"), Get("failed.0.x"), Get("failed.0.y"));
        AddMessage("message-failed-load", 0, Get("failed.0.loadingV"), Get("failed.0.width"), Get("failed.0.x"), Get("failed.0.y"));
        AddMessage("message-failed-1", 0, Get("failed.1.v"), Get("failed.0.width"), Get("failed.1.x"), Get("failed.1.y"));
        AddMessage("message-failed-2", Get("failed.2.u"), Get("failed.1.v"), Get("failed.2.width"), Get("failed.2.x"), Get("failed.2.y"));

        // 中止=×ボタン ends the two messages the player closes, at the same place.
        AddMessage("message-cancel", Get("noFile.2.u"), Get("noFile.2.v"), Get("noFile.2.width"), Get("noFile.2.x"), Get("noFile.2.y"));
        foreach (string field in new[] { "x", "y", "u", "v", "width" })
        {
            if (Get($"noFile.2.{field}") != Get($"failed.3.{field}"))
                throw new InvalidDataException($"The cancel lines of messages 3 and 9 differ by their {field}.");
        }
    }

    private void CheckSprites()
    {
        foreach (OptionsSprite sprite in _sprites)
            CheckSprite(sprite, Images.Single(candidate => candidate.Name == sprite.ImageName).Pixels);
    }

    // A rectangle outside its image, or with nothing in it, means the constants are not those of this image.
    internal static void CheckSprite(OptionsSprite sprite, PsxImageDecoder.RgbaImage image)
    {
        if (!new Rectangle(0, 0, image.Width, image.Height).Contains(sprite.Source))
            throw new InvalidDataException($"The sprite '{sprite.Name}' {sprite.Source} is outside '{sprite.ImageName}'.");

        for (int y = sprite.Source.Top; y < sprite.Source.Bottom; y++)
        {
            for (int x = sprite.Source.Left; x < sprite.Source.Right; x++)
            {
                if (image.Rgba[(y * image.Width + x) * 4 + 3] != 0)
                    return;
            }
        }

        throw new InvalidDataException($"The sprite '{sprite.Name}' {sprite.Source} is empty in '{sprite.ImageName}'.");
    }

    private int RowHeight => Get("sheet.rowHeight");

    private int Get(string name) => _constants.Get(name);

    // The values all stand where the slide leaves them.
    private void AddBox(string value, int u, int v, int width, int y)
        => AddSheet($"options-value-{value}", u, v, width, RowHeight, Get($"{value}.startX") + _constants.SlideDistance, y);

    private void AddChoice(string value, int u, int v, int width, int x, int y)
        => AddSheet($"options-choice-{value}", u, v, width, RowHeight, x, y);

    private void AddSheet(string name, int u, int v, int width, int height, int left, int top)
        => _sprites.Add(new OptionsSprite(name, SheetImage, new Rectangle(u, v, width, height), OnScreen(left, top)));

    private void AddMessage(string name, int u, int v, int width, int left, int top)
        => _sprites.Add(new OptionsSprite(name, MessagesImage, new Rectangle(u, v, width, Get("message.height")), OnScreen(left, top)));

    private Point OnScreen(int left, int top) => new(_center.X + left, _center.Y + top);

    private static string FileName(string row) => row == "saveLoad" ? "save-load" : row;

    private static PsxImageDecoder.PsxImageFormat Format(PsxImageDecoder.PsxPixelMode mode) => new(mode, HardwareTransparency: true);

    // Bits 24 and 25 of a GsSPRITE attribute: 0 is 4 bits a pixel, 1 is 8.
    private PsxImageDecoder.PsxPixelMode PixelMode(string attributeHigh) => PixelMode(attributeHigh, Get(attributeHigh));

    internal static PsxImageDecoder.PsxPixelMode PixelMode(string attributeHigh, int value)
    {
        var mode = (PsxImageDecoder.PsxPixelMode)(value >> 8 & 3);
        return Enum.IsDefined(mode) ? mode : throw new InvalidDataException($"SELECT.EXE: '{attributeHigh}' is not a mode of an image.");
    }
}
