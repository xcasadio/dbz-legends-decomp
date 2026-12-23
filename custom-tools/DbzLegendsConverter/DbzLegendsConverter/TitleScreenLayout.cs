using CasaEngine.EditorServices;
using CasaEngine.Framework.Assets.Sprites;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>One image of a layer: a sprite asset, its top-left corner on the screen once the entrance is over, and its size there.</summary>
public sealed record TitleScreenImage(string SpriteName, Point Position, Point Size);

/// <summary>A part of the title screen that moves and shows as a whole, with how far from its place the entrance starts it.</summary>
public sealed record TitleScreenLayer(string ElementName, bool IsBand, int StartOffsetX, IReadOnlyList<TitleScreenImage> Images);

/// <summary>
/// Where UpdateTitleScreen @ 0x80021E28 draws each TITLE.B group and the two darkening bands, in pixels of the display
/// (<see cref="TitleExeConstants.DisplayWidth"/> by <see cref="TitleExeConstants.DisplayHeight"/>, origin top-left).
/// </summary>
public static class TitleScreenLayout
{
    public const string PressStartElement = "pressStart";

    /// <summary>
    /// Screen pixels per unit of a sprite group's x, from the GTE projection of DrawSpriteGroup @ 0x80048F88. Measured
    /// against a PCSX-Redux capture of the title screen (tasks.md 4.1), not derived from the GTE registers.
    /// </summary>
    public const float GroupProjectionScale = 0.5f;

    // Group roles, in TITLE.B group order (TitleScreenAssetWriter.GroupNames).
    private const int BackgroundLeft = 0, BackgroundRight = 1, Logo = 2, Copyright = 3, PressStart = 4;

    // The band image (design, decision 9). UpdateTitleScreen state 0 uploads one 0xFFFF texel (0x80022084) to VRAM
    // (0x180, 0xfe) with LoadImageInVram @ 0x800220A4; both bands sample it. Here it is a white image the size of the
    // larger band.
    private const string BandImageName = "title-band";

    /// <summary>
    /// The layers from back to front: the background, the bands that darken it, then the text. Writes the band image and
    /// the band sprites, which do not come from TITLE.B.
    /// </summary>
    public static IReadOnlyList<TitleScreenLayer> WriteBandAssetsAndBuild(TitleScreenAssets assets, TitleExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(constants);

        var layers = new List<TitleScreenLayer>
        {
            Group("backgroundLeft", BackgroundLeft, assets, constants),
            Group("backgroundRight", BackgroundRight, assets, constants),
        };
        layers.AddRange(WriteBands(constants));
        layers.Add(Group("logo", Logo, assets, constants));
        layers.Add(Group("copyright", Copyright, assets, constants));
        layers.Add(Group(PressStartElement, PressStart, assets, constants));

        if (assets.Sprites.Any(sprite => sprite.GroupIndex > PressStart))
            throw new InvalidDataException("TITLE.B holds a sprite group that has no role on the title screen.");

        return layers;
    }

    private static TitleScreenLayer Group(string elementName, int groupIndex, TitleScreenAssets assets, TitleExeConstants constants)
    {
        (int startGroupX, int finalGroupX) = GroupX(groupIndex, constants);
        Point origin = Whole(GroupOriginOnScreen(finalGroupX, constants), elementName);
        Point start = Whole(GroupOriginOnScreen(startGroupX, constants), elementName);

        // An MGUI Image draws the rectangle of the sprite and not its origin, so the place of its top-left corner is
        // computed here: DrawSpriteGroup puts it at (localX - bias, localY - bias) from the group origin.
        var images = assets.Sprites
            .Where(sprite => sprite.GroupIndex == groupIndex)
            .Select(sprite => new TitleScreenImage(sprite.Name, new Point(
                origin.X + sprite.Record.LocalX - constants.LocalOriginBias,
                origin.Y + sprite.Record.LocalY - constants.LocalOriginBias),
                new Point(sprite.Record.Width, sprite.Record.Height)))
            .ToList();

        return new TitleScreenLayer(elementName, IsBand: false, start.X - origin.X, images);
    }

    /// <summary>
    /// The group's x at the start and at the end of the entrance (UpdateTitleScreen @ 0x80021E28). The slide offset goes
    /// from <see cref="TitleExeConstants.SlideStartOffset"/> to 0: the logo enters from the left (x = bias - offset), the
    /// copyright from the right (x = offset + bias). PRESS START is drawn only in state 3, at its blink offset + bias.
    /// </summary>
    private static (int Start, int Final) GroupX(int groupIndex, TitleExeConstants constants) => groupIndex switch
    {
        BackgroundLeft => (constants.BackgroundLeftX, constants.BackgroundLeftX),
        BackgroundRight => (constants.BackgroundRightX, constants.BackgroundRightX),
        Logo => (constants.LogoXBias - constants.SlideStartOffset, constants.LogoXBias),
        Copyright => (constants.SlideStartOffset + constants.CopyrightXBias, constants.CopyrightXBias),
        PressStart => (constants.PressStartXBias, constants.PressStartXBias),
        _ => throw new ArgumentOutOfRangeException(nameof(groupIndex)),
    };

    /// <summary>Screen position of a group origin: the GTE screen offset plus the projected group x; every group has y = 0.</summary>
    public static Vector2 GroupOriginOnScreen(int groupX, TitleExeConstants constants)
        => new(constants.ScreenOffsetX + groupX * GroupProjectionScale, constants.ScreenOffsetY);

    /// <summary>
    /// The band tint: the POLY_FT4 colour 0x60 (0x80022034) on the PSX scale where 0x80 is the texel unchanged, so the
    /// subtracted colour is 0x60 / 0x80 = 75 % of white.
    /// </summary>
    public static Color BandColor(TitleExeConstants constants)
    {
        int channel = (int)MathF.Round(constants.BandBrightness * 255f / constants.FadeInTarget, MidpointRounding.AwayFromZero);
        return new Color(channel, channel, channel, 255);
    }

    // A Canvas places its children on whole pixels.
    private static Point Whole(Vector2 position, string elementName)
    {
        if (position.X != MathF.Floor(position.X) || position.Y != MathF.Floor(position.Y))
            throw new InvalidDataException($"The title screen draws '{elementName}' at {position}, which is not a whole pixel.");

        return position.ToPoint();
    }

    private static IEnumerable<TitleScreenLayer> WriteBands(TitleExeConstants constants)
    {
        int width = constants.BandWidth;
        int upperHeight = constants.UpperBandBottom;
        int lowerHeight = constants.LowerBandBottom - constants.LowerBandTop;
        int imageHeight = Math.Max(upperHeight, lowerHeight);

        byte[] rgba = new byte[width * imageHeight * 4];
        Array.Fill(rgba, (byte)0xFF);
        Guid textureId = TitleScreenAssetWriter.WriteTexture(new PsxImageDecoder.RgbaImage(width, imageHeight, rgba), BandImageName);

        string upper = WriteBandSprite("title-band-upper", textureId, width, upperHeight);
        string lower = WriteBandSprite("title-band-lower", textureId, width, lowerHeight);

        // The bands are screen-space quads: x0 = -x for the upper band and x0 = x for the lower one, x going from
        // BandStartX to 0 (UpdateTitleScreen states 0 and 2).
        yield return new TitleScreenLayer("bandUpper", IsBand: true, -constants.BandStartX,
            new[] { new TitleScreenImage(upper, Point.Zero, new Point(width, upperHeight)) });
        yield return new TitleScreenLayer("bandLower", IsBand: true, constants.BandStartX,
            new[] { new TitleScreenImage(lower, new Point(0, constants.LowerBandTop), new Point(width, lowerHeight)) });
    }

    private static string WriteBandSprite(string name, Guid textureId, int width, int height)
    {
        string relativePath = Path.Combine(TitleScreenAssetWriter.SpritesDirectory, name + ".sprite");
        var spriteData = new SpriteData(Ids.For("sprite:" + relativePath))
        {
            Name = name,
            SpriteSheetAssetId = textureId,
            PositionInTexture = new Rectangle(0, 0, width, height),
            Origin = Point.Zero,
        };

        EditorAssetWriterService.SaveAsset(relativePath, spriteData);
        EditorAssetCatalogService.Add(spriteData.Id, name, relativePath);
        return name;
    }
}
