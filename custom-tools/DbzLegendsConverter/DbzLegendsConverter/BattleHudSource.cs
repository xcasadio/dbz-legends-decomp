using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>What the converter reads for the teams and the display of a battle.</summary>
/// <param name="Portraits">The three drawings of the 38 heads.</param>
/// <param name="Pictures">The parts of the display, each one with the colours the game gives it.</param>
public sealed record BattleHudSource(BattleRulesConstants Constants, IReadOnlyList<SheetPicture> Portraits, IReadOnlyList<SheetPicture> Pictures)
{
    // The palettes of OV_CHR_A.B, as InitSlotRecords @ 0x800594B4 and FUN_80062A1C give them to the parts. The first two are the
    // colours of the teams.
    private const int Team1Palette = 0, Team2Palette = 1, BarPalette = 2, TextPalette = 5, PausePalette = 6;

    private const int DigitCount = 10, DigitWidth = 24, DigitHeight = 32;

    /// <summary>The rows of the bar of the gauge on the screen (0x80059E94: 199 to 215).</summary>
    private const int GradientHeight = 16;

    // The parts of the picture of the panels.
    private static readonly Rectangle Panel = new(0, 0, 0x60, 0x18), HealthBar = new(0x60, 0, 8, 8), KiBar = new(0x60, 8, 8, 8),
        Connect = new(0x30, 0x38, 0x38, 0x10), Pause = new(0x28, 0x68, 0x50, 0x18);

    // The letters of "HiCONNECT" (0x80084220).
    private static readonly (char Letter, int X, int Y)[] Letters =
        [('h', 0x30, 0x48), ('i', 0x40, 0x48), ('c', 0x50, 0x48), ('o', 0x60, 0x48), ('n', 0x70, 0x48), ('e', 0x30, 0x58), ('t', 0x40, 0x58)];

    private static readonly Rectangle GaugeLeft = new(0, 0, 80, 32), GaugeRight = new(0, 32, 80, 32);

    /// <exception cref="InvalidDataException">VS.EXE or a picture is not the expected one; the message names it.</exception>
    public static BattleHudSource Read(ConverterInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        BattleRulesConstants constants = BattleRulesConstants.Read(inputs.VsExePath);
        byte[] faces = File.ReadAllBytes(Path.Combine(inputs.InputDirectory, ConverterInputs.FacePicture));
        byte[] display = File.ReadAllBytes(Path.Combine(inputs.InputDirectory, ConverterInputs.BattleHudPicture));
        return new BattleHudSource(constants, ReadPortraits(faces), ReadPictures(BattleHudImageLoader.Read(display, ConverterInputs.BattleHudPicture), constants));
    }

    private static SheetPicture[] ReadPortraits(byte[] file) =>
    [
        .. from character in Enumerable.Range(1, FaceLoader.FaceCount)
           from expression in Enum.GetValues<FighterExpression>()
           select new SheetPicture(FighterPortraits.SpriteName(character, expression),
               FaceLoader.Decode(file, character, Drawing(expression), ConverterInputs.FacePicture)),
    ];

    private static FaceDrawing Drawing(FighterExpression expression) => expression switch
    {
        FighterExpression.Hurt => FaceDrawing.Hurt,
        FighterExpression.Attacking => FaceDrawing.Attacking,
        _ => FaceDrawing.Normal,
    };

    private static List<SheetPicture> ReadPictures(BattleHudImages images, BattleRulesConstants constants)
    {
        var pictures = new List<SheetPicture>();
        void Add(string name, BattleHudPicture picture, int palette, Rectangle part)
            => pictures.Add(new SheetPicture(name, Crop(images.Decode(picture, palette), part)));

        foreach ((string team, int palette) in new[] { ("team1", Team1Palette), ("team2", Team2Palette) })
        {
            Add($"hud-panel-{team}", BattleHudPicture.Panels, palette, Panel);
            Add($"hud-connect-{team}", BattleHudPicture.Panels, palette, Connect);
        }

        Add("hud-health-bar", BattleHudPicture.Panels, BarPalette, HealthBar);
        Add("hud-ki-bar", BattleHudPicture.Panels, BarPalette, KiBar);
        foreach ((char letter, int x, int y) in Letters)
            Add($"hud-letter-{letter}", BattleHudPicture.Panels, TextPalette, new Rectangle(x, y, 16, 16));
        for (int digit = 0; digit < DigitCount; digit++)
            Add($"hud-digit-{digit}", BattleHudPicture.Digits, TextPalette, new Rectangle(digit * DigitWidth, 0, DigitWidth, DigitHeight));
        Add("hud-pause", BattleHudPicture.Panels, PausePalette, Pause);
        Add("hud-gauge-frame-left", BattleHudPicture.Gauge, 0, GaugeLeft);
        Add("hud-gauge-frame-right", BattleHudPicture.Gauge, 0, GaugeRight);
        pictures.Add(new SheetPicture("hud-gauge-team1", Gradient(constants.Team1Gradient)));
        pictures.Add(new SheetPicture("hud-gauge-team2", Gradient(constants.Team2Gradient)));
        return pictures;
    }

    private static PsxImageDecoder.RgbaImage Crop(PsxImageDecoder.RgbaImage image, Rectangle part)
    {
        var rgba = new byte[part.Width * part.Height * 4];
        for (int y = 0; y < part.Height; y++)
            image.Rgba.AsSpan(((part.Y + y) * image.Width + part.X) * 4, part.Width * 4).CopyTo(rgba.AsSpan(y * part.Width * 4));
        return new PsxImageDecoder.RgbaImage(part.Width, part.Height, rgba);
    }

    /// <summary>One colour per column, on all the rows.</summary>
    private static PsxImageDecoder.RgbaImage Gradient(ReadOnlyMemory<byte> colors)
    {
        byte[] rows = Enumerable.Repeat(colors.ToArray(), GradientHeight).SelectMany(row => row).ToArray();
        return PsxImageDecoder.DecodeToRgba(rows, new PsxImageDecoder.PsxImageLayout(BattleRulesConstants.GradientColors, GradientHeight),
            new PsxImageDecoder.PsxImageFormat(PsxImageDecoder.PsxPixelMode.Bpp16));
    }
}

/// <summary>Writes the assets of the teams and of the display. The catalog is not saved here: the project writer saves it once.</summary>
public static class BattleHudWriter
{
    public const string PortraitSheetName = "battle-portraits", PictureSheetName = "battle-hud";

    // Four heads per row; the pictures of the display fit in the same width.
    private const int SheetWidth = 12 * (FaceLoader.Size + 1) - 1;

    /// <param name="stepsPerSecond">The rate of the game, whose values are per step.</param>
    public static void Write(BattleHudSource hud, BattleFlightConstants flight, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(hud);
        SpriteSheet.Pack(hud.Portraits, SheetWidth).Write(PortraitSheetName);
        SpriteSheet.Pack(hud.Pictures, SheetWidth).Write(PictureSheetName);
        BattleRulesDataWriter.Write(hud.Constants, flight, stepsPerSecond);
    }
}
