using CasaEngine.Framework.Rendering.Environment;
using CasaEngine.Framework.Rendering.Models;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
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
    /// How much brighter than the ground the fog is. The game multiplies the colour of each pixel; the brighter the fog,
    /// the smaller the part of the ground it hides, so the picture of the ground keeps its contrast far away.
    /// </summary>
    public const float FogColorIntensity = 8f;

    public static World Build(
        BattleArenaSource arena, VsExeConstants constants, string name, string relativePath)
    {
        var world = new World { Name = name, FileName = relativePath };
        // The project keeps the 320x240 display of the menus; a battle uses the whole window at its real size, and its
        // screens keep the 320x240 design resolution of the project.
        world.UsesWindowResolution = true;
        world.ScalesUIInWindow = true;
        // The default mode ignores the colour of the world and shows the one of the view.
        world.EnvironmentSettings.BackgroundMode = EnvironmentBackgroundMode.SolidColor;
        world.EnvironmentSettings.BackgroundColor = BackgroundColor(constants.BackgroundColors[arena.Number - 1]);
        // It keeps the backdrop behind what the camera looks at.
        world.GameplayProxyClassName = typeof(ArenaScript).FullName;
        // The rules of a battle run at this step, so that a fight is the same at every frame rate.
        world.CharacterMotionFixedTimeStep = 1f / 60;
        SetFog(world.EnvironmentSettings.Fog, constants, arena.Ground);
        return world;
    }

    /// <param name="priority">The higher one is drawn over the other.</param>
    public static Entity ModelEntity(string worldName, string name, Guid modelId, int priority, Vector3 place)
        => new(Ids.For($"entity:{worldName}:{name}"))
        {
            Name = name,
            RootComponent = new StaticModelComponent
            {
                Name = name, StaticModelAssetId = modelId, LocalPosition = place,
                // The game draws the scenery first: the ground never hides the feet of a fighter.
                RenderLayer = MeshRenderLayer.Background, BackgroundPriority = priority,
            },
        };

    /// <summary>The colour as the console shows it: 5 bits per component, widened like the texels of the pictures.</summary>
    public static Color BackgroundColor(ArenaColor stored)
    {
        static int Shown(byte component) => (component >> 3) * 255 / 31;
        return new Color(Shown(stored.R), Shown(stored.G), Shown(stored.B));
    }

    /// <summary>
    /// The game multiplies the ground colour c by 1 + depth / 8192, at most by 2. A linear fog of colour kc, with an
    /// opacity of 1 / (k - 1) reached at 8192, gives the same result; c is the mean colour of the ground. The backdrop
    /// has a material without fog, because the game brightens the ground only.
    /// </summary>
    private static void SetFog(FogSettings fog, VsExeConstants constants, PsxImageDecoder.RgbaImage ground)
    {
        float brightest = (constants.GroundShadeMax + 1f) / NeutralShade;
        float fullDepth = constants.GroundShadeDepthBase * ShadeDepthDivisor;

        fog.Mode = FogMode.Linear;
        fog.Color = MeanColor(ground);
        fog.ColorIntensity = FogColorIntensity;
        fog.Start = 0;
        fog.End = fullDepth;
        fog.MaxOpacity = (brightest - 1) / (FogColorIntensity - 1);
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
