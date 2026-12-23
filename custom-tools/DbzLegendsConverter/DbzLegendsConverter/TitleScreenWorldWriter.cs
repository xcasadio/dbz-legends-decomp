using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>The role of an entity of the title world, which decides how the cutscene animates it.</summary>
public enum TitleEntityRole
{
    Background,
    Logo,
    Copyright,
    PressStart,
    Band,
}

/// <summary>One entity of the title world, with where it starts and where the entrance brings it.</summary>
public sealed record TitleWorldEntity(
    string Name,
    string SpriteName,
    TitleEntityRole Role,
    Vector2 Start,
    Vector2 Final,
    bool StartsVisible,
    int DrawOrder,
    SpriteBlendMode BlendMode,
    Color Color);

/// <summary>What <see cref="TitleScreenWorldWriter.Write"/> wrote.</summary>
public sealed record TitleScreenWorld(string RelativePath, IReadOnlyList<TitleWorldEntity> Entities);

/// <summary>
/// Writes the title screen world: one entity per TITLE.B sprite, the two darkening bands and a 2D camera, through
/// <see cref="EditorWorldWriter.SaveWorld(World, IReadOnlyList{Entity})"/>. The world holds the layout at the start of the
/// entrance; the cutscene (task 4.2) moves, tints, shows and hides the entities.
/// </summary>
public static class TitleScreenWorldWriter
{
    public const string WorldName = "TitleScreen";
    public const string WorldRelativePath = WorldName + ".world";

    /// <summary>
    /// Screen pixels per unit of a sprite group's x, from the GTE projection of DrawSpriteGroup @ 0x80048F88. Measured
    /// against a PCSX-Redux capture of the title screen (tasks.md 4.1), not derived from the GTE registers.
    /// </summary>
    public const float GroupProjectionScale = 0.5f;

    // Group roles, in TITLE.B group order (TitleScreenAssetWriter.GroupNames).
    private const int BackgroundLeft = 0, BackgroundRight = 1, Logo = 2, Copyright = 3, PressStart = 4;

    // Draw order at equal z (ADR-0131 of CasaEngine): the background, then the bands that darken it, then the text.
    private const int BackgroundDrawOrder = 0, BandDrawOrder = 1, ForegroundDrawOrder = 2;

    // The band image (design, decision 9). UpdateTitleScreen state 0 uploads one 0xFFFF texel (0x80022084) to VRAM
    // (0x180, 0xfe) with LoadImageInVram @ 0x800220A4; both bands sample it. Here it is a white image the size of the
    // larger band.
    public const string BandImageName = "title-band";

    /// <summary>
    /// The entities of the title world, in draw submission order: one per TITLE.B sprite, then the two bands. Writes the
    /// band image and the band sprites, which do not come from TITLE.B.
    /// </summary>
    public static IReadOnlyList<TitleWorldEntity> WriteBandAssetsAndLayout(TitleScreenAssets assets, TitleExeConstants constants)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(constants);

        var layout = new List<TitleWorldEntity>();
        foreach (TitleSpriteAsset sprite in assets.Sprites)
        {
            (int startGroupX, int finalGroupX) = GroupX(sprite.GroupIndex, constants);
            TitleEntityRole role = Role(sprite.GroupIndex);
            layout.Add(new TitleWorldEntity(
                sprite.Name,
                sprite.Name,
                role,
                ToWorld(GroupOriginOnScreen(startGroupX, constants), constants),
                ToWorld(GroupOriginOnScreen(finalGroupX, constants), constants),
                StartsVisible: role != TitleEntityRole.PressStart,
                role == TitleEntityRole.Background ? BackgroundDrawOrder : ForegroundDrawOrder,
                SpriteBlendMode.Opaque,
                Color.White));
        }

        foreach ((string name, Vector2 start, Vector2 final) in WriteBands(constants))
        {
            layout.Add(new TitleWorldEntity(name, name, TitleEntityRole.Band, start, final, StartsVisible: true,
                BandDrawOrder, SpriteBlendMode.Subtractive, BandColor(constants)));
        }

        return layout;
    }

    /// <summary>Writes the world with the layout's entities and a 2D camera; the world starts the given cutscene.</summary>
    public static TitleScreenWorld Write(IReadOnlyList<TitleWorldEntity> layout, Guid startupCutsceneAssetId)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var entities = new List<Entity>(layout.Count + 1) { CreateCamera() };
        foreach (TitleWorldEntity entity in layout)
        {
            entities.Add(CreateSpriteEntity(entity.Name, entity.SpriteName, entity.Start, entity.DrawOrder, entity.BlendMode,
                entity.Color, entity.StartsVisible));
        }

        var world = new World { Name = WorldName, FileName = WorldRelativePath, StartupCutsceneAssetId = startupCutsceneAssetId };
        world.EnvironmentSettings.BackgroundColor = Color.Black;
        EditorWorldWriter.SaveWorld(world, entities);
        EditorAssetCatalogService.Add(world.Id, WorldName, WorldRelativePath);

        return new TitleScreenWorld(WorldRelativePath, layout);
    }

    private static TitleEntityRole Role(int groupIndex) => groupIndex switch
    {
        BackgroundLeft or BackgroundRight => TitleEntityRole.Background,
        Logo => TitleEntityRole.Logo,
        Copyright => TitleEntityRole.Copyright,
        PressStart => TitleEntityRole.PressStart,
        _ => throw new InvalidDataException($"TITLE.B group {groupIndex} has no role on the title screen."),
    };

    /// <summary>
    /// The group's x at the start and at the end of the entrance (UpdateTitleScreen @ 0x80021E28). The slide offset goes
    /// from <see cref="TitleExeConstants.SlideStartOffset"/> to 0: the logo enters from the left (x = bias - offset), the
    /// copyright from the right (x = offset + bias). PRESS START is drawn only in state 3, at its blink offset + bias.
    /// </summary>
    public static (int Start, int Final) GroupX(int groupIndex, TitleExeConstants constants) => groupIndex switch
    {
        BackgroundLeft => (constants.BackgroundLeftX, constants.BackgroundLeftX),
        BackgroundRight => (constants.BackgroundRightX, constants.BackgroundRightX),
        Logo => (constants.LogoXBias - constants.SlideStartOffset, constants.LogoXBias),
        Copyright => (constants.SlideStartOffset + constants.CopyrightXBias, constants.CopyrightXBias),
        PressStart => (constants.PressStartXBias, constants.PressStartXBias),
        _ => throw new InvalidDataException($"TITLE.B group {groupIndex} has no role on the title screen."),
    };

    /// <summary>Screen position of a group origin: the GTE screen offset plus the projected group x; every group has y = 0.</summary>
    public static Vector2 GroupOriginOnScreen(int groupX, TitleExeConstants constants)
        => new(constants.ScreenOffsetX + groupX * GroupProjectionScale, constants.ScreenOffsetY);

    /// <summary>PSX screen pixels (origin top-left, y down) to world units (camera centred on the origin, y up), on the
    /// display of <see cref="TitleExeConstants.DisplayWidth"/> by <see cref="TitleExeConstants.DisplayHeight"/>.</summary>
    public static Vector2 ToWorld(Vector2 screen, TitleExeConstants constants)
        => new(screen.X - constants.DisplayWidth / 2f, constants.DisplayHeight / 2f - screen.Y);

    /// <summary>
    /// The band tint: the POLY_FT4 colour 0x60 (0x80022034) on the PSX scale where 0x80 is the texel unchanged, so the
    /// subtracted colour is 0x60 / 0x80 = 75 % of white.
    /// </summary>
    public static Color BandColor(TitleExeConstants constants)
    {
        int channel = (int)MathF.Round(constants.BandBrightness * 255f / constants.FadeInTarget, MidpointRounding.AwayFromZero);
        return new Color(channel, channel, channel, 255);
    }

    private static IEnumerable<(string Name, Vector2 Start, Vector2 Final)> WriteBands(TitleExeConstants constants)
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
        yield return (upper,
            ToWorld(new Vector2(-constants.BandStartX, 0), constants), ToWorld(Vector2.Zero, constants));
        yield return (lower,
            ToWorld(new Vector2(constants.BandStartX, constants.LowerBandTop), constants),
            ToWorld(new Vector2(0, constants.LowerBandTop), constants));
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

    private static Entity CreateCamera()
    {
        // Camera2dComponent has no id constructor: its component id changes from run to run (tasks.md, open points).
        return new Entity(Ids.For("entity:camera")) { Name = "camera", RootComponent = new Camera2dComponent { Name = "camera" } };
    }

    /// <summary>
    /// A sprite entity. The sprite is named through the component's public <see cref="StaticSpriteComponent.Load"/> with a
    /// node that carries only the keys that method requires (author decision of 2026-12-22, tasks.md 4.1): the engine has no
    /// other way to name the sprite of a component outside a running game. The world file is then written by the engine.
    /// </summary>
    private static Entity CreateSpriteEntity(string name, string spriteName, Vector2 position, int drawOrder,
        SpriteBlendMode blendMode, Color color, bool visible)
    {
        // Load requires a local transform: the identity, then the position through the public property.
        var identityTransform = new JObject
        {
            ["position"] = new JObject { ["x"] = 0, ["y"] = 0, ["z"] = 0 },
            ["scale"] = new JObject { ["x"] = 1, ["y"] = 1, ["z"] = 1 },
            ["rotation"] = new JObject { ["x"] = 0, ["y"] = 0, ["z"] = 0, ["w"] = 1 },
        };

        var component = new StaticSpriteComponent();
        component.Load(new JObject
        {
            ["id"] = Ids.For("component:" + name),
            ["name"] = name,
            ["local_transform"] = identityTransform,
            ["children_component"] = new JArray(),
            ["spriteDataName"] = spriteName,
        });
        component.LocalPosition = new Vector3(position, 0f);
        component.DrawOrder = drawOrder;
        component.BlendMode = blendMode;
        component.Color = color;

        var entity = new Entity(Ids.For("entity:" + name)) { Name = name, RootComponent = component };
        entity.IsVisible = visible;
        return entity;
    }
}
