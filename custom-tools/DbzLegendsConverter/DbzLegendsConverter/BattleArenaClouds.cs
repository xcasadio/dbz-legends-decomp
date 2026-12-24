using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>The cloud picture of one arena, to be added to the background, and the group that places it.</summary>
/// <param name="Arena">Arena number, 1 to 8, as in the file name.</param>
public sealed record BattleArenaCloud(int Arena, SpriteGroupPart Group, PsxImageDecoder.RgbaImage Image)
{
    /// <exception cref="InvalidDataException">A file is not a readable arena file; the message names it.</exception>
    public static IReadOnlyList<BattleArenaCloud> ReadAll(ConverterInputs inputs, BattleFlightConstants constants)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(constants);
        return Enumerable.Range(1, VsExeConstants.ArenaCount).Select(arena =>
        {
            string name = ConverterInputs.ArenaTextures(arena);
            byte[] file = File.ReadAllBytes(Path.Combine(inputs.InputDirectory, name));
            SpriteGroupPart group = constants.CloudGroupOf(arena);
            return new BattleArenaCloud(arena, group, StgTxLoader.DecodeClouds(file, StgTxLoader.ReadRecords(file, name), name, group));
        }).ToArray();
    }
}

/// <summary>
/// Writes the cloud pictures under <see cref="EngineEnvironment.ProjectPath"/>, as one texture and one sprite per arena. The
/// catalog is not saved here: the project writer saves it once.
/// </summary>
public static class BattleArenaCloudWriter
{
    public static string Name(int arena) => $"arena-{arena}-cloud";

    public static string SpritePath(int arena) => Path.Combine(BattleArenaWriter.Directory, Name(arena) + ".sprite");

    /// <summary>The clouds of an arena, at the places of the game, always visible (design of add-battle-flight, decision 10).</summary>
    public static IEnumerable<Entity> BuildEntities(string worldName, int arena, BattleFlightConstants flight)
    {
        ArgumentNullException.ThrowIfNull(flight);
        return flight.Clouds.Select((place, i) =>
        {
            string name = $"{ArenaScript.CloudPrefix}{i + 1}";
            StaticSpriteComponent sprite = FighterWorldWriter.Sprite(worldName, name, Name(arena));
            // The axes of the game: y down, z away.
            sprite.LocalPosition = new Vector3(place.X, -place.Y, -place.Z);
            sprite.LocalScale = new Vector3(flight.CloudUnitsPerPixel, flight.CloudUnitsPerPixel, 1);
            sprite.OrientationMode = SpriteOrientationMode.FaceCamera;
            sprite.BlendMode = SpriteBlendMode.Additive;
            sprite.Translucent = true;
            return new Entity(Ids.For($"entity:{worldName}:{name}")) { Name = name, RootComponent = sprite };
        });
    }

    public static void Write(IReadOnlyList<BattleArenaCloud> clouds)
    {
        ArgumentNullException.ThrowIfNull(clouds);
        System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, BattleArenaWriter.Directory));
        foreach (BattleArenaCloud cloud in clouds)
        {
            string name = Name(cloud.Arena);
            string path = SpritePath(cloud.Arena);
            var sprite = new SpriteData(Ids.For("sprite:" + path))
            {
                Name = name,
                SpriteSheetAssetId = TitleScreenAssetWriter.WriteTexture(cloud.Image, name),
                PositionInTexture = new Rectangle(0, 0, cloud.Image.Width, cloud.Image.Height),
                // The place of the cloud in the world, from the top-left corner of the picture.
                Origin = new Point(FighterArchiveLoader.LocalOrigin - cloud.Group.LocalX, FighterArchiveLoader.LocalOrigin - cloud.Group.LocalY),
            };
            EditorAssetWriterService.SaveAsset(path, sprite);
            EditorAssetCatalogService.Add(sprite.Id, name, path);
        }
    }
}
