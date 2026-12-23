using CasaEngine.Framework.Rendering.Environment;
using CasaEngine.Framework.Rendering.Models;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>Builds the world of a battle arena: its ground, its backdrop, its sky colour and its fog.</summary>
public static class BattleArenaWorlds
{
    // The colour factor that leaves a console polygon unchanged.
    private const int NeutralShade = 0x80;

    // DrawStageGroundGrid @ 0x80041724 works on a quarter of the depth.
    private const int ShadeDepthDivisor = 4;

    /// <summary>
    /// How fast the fog thins out above the ground, per world unit: 10 units up, almost nothing is left. The game
    /// brightens the ground only; here the part of the backdrop below the ground, 28 units, still gets the fog.
    /// </summary>
    public const float FogHeightFalloff = 0.2f;

    public static World Build(
        BattleArenaSource arena, VsExeConstants constants, PsxImageDecoder.RgbaImage shownGround,
        string name, string relativePath)
    {
        var world = new World { Name = name, FileName = relativePath };
        // The default mode ignores the colour of the world and shows the one of the view.
        world.EnvironmentSettings.BackgroundMode = EnvironmentBackgroundMode.SolidColor;
        world.EnvironmentSettings.BackgroundColor = BackgroundColor(constants.BackgroundColors[arena.Number - 1]);
        SetFog(world.EnvironmentSettings.Fog, constants, shownGround);
        return world;
    }

    /// <summary>
    /// A model of the scenery, behind everything else. A higher <paramref name="priority"/> draws later: the game draws
    /// the foot of the backdrop, which goes below the ground, over the ground.
    /// </summary>
    public static Entity SceneryEntity(string worldName, string name, Guid modelId, int priority)
        => new(Ids.For($"entity:{worldName}:{name}"))
        {
            Name = name,
            RootComponent = new StaticModelComponent
            {
                Name = name,
                StaticModelAssetId = modelId,
                RenderLayer = MeshRenderLayer.Background,
                BackgroundPriority = priority,
            },
        };

    /// <summary>The colour as the console shows it: 5 bits per component, widened like the texels of the pictures.</summary>
    public static Color BackgroundColor(ArenaColor stored)
    {
        static int Shown(byte component) => (component >> 3) * 255 / 31;
        return new Color(Shown(stored.R), Shown(stored.G), Shown(stored.B));
    }

    /// <summary>
    /// The game multiplies the ground colour c by 1 + depth / 8192, at most by 2. A linear fog of colour 2c which is
    /// complete at 8192 gives the same result; c is the mean colour of the ground.
    /// </summary>
    private static void SetFog(FogSettings fog, VsExeConstants constants, PsxImageDecoder.RgbaImage shownGround)
    {
        float brightest = (constants.GroundShadeMax + 1f) / NeutralShade;
        float fullDepth = constants.GroundShadeDepthBase * ShadeDepthDivisor;

        fog.Mode = FogMode.Linear;
        fog.Color = Vector3.Min(MeanColor(shownGround) * brightest, Vector3.One);
        fog.Start = 0;
        fog.HeightFalloffEnabled = true;
        fog.Height = 0;
        fog.HeightFalloff = FogHeightFalloff;
        // The engine multiplies the distance by the mean attenuation along the view ray (Fog.fxh). It is the same for
        // every ground point, and valid for the height of the opening camera only.
        float falloff = FogHeightFalloff * BattleArenaCamera.EyeHeight(constants);
        fog.End = fullDepth * (1 - MathF.Exp(-falloff)) / falloff;
    }

    private static Vector3 MeanColor(PsxImageDecoder.RgbaImage image)
    {
        long r = 0, g = 0, b = 0;
        for (int i = 0; i < image.Rgba.Length; i += 4)
        {
            r += image.Rgba[i];
            g += image.Rgba[i + 1];
            b += image.Rgba[i + 2];
        }

        return new Vector3(r, g, b) / (image.Rgba.Length / 4 * 255f);
    }
}
