using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PsxTools;
using System;
using System.Collections.Generic;
using System.IO;

namespace DbzLegendsAnalyser.Viewers
{
    /// <summary>
    /// Viewer for SUB\TITLE.B.
    /// The file starts with two offsets: word0 -> sprite-group table, word1 -> 6-entry image load script.
    /// </summary>
    public class TITLE_B_View : ImageAnalyserView
    {
        private const int FinalScreenWidth = 320;
        private const int FinalScreenHeight = 240;

        private static readonly string[] KnownGroupNames =
        {
            "background left slice",
            "background right slice",
            "logo top",
            "copyright bottom",
            "press start"
        };

        private sealed class DecodedResource
        {
            public TitleBAtlas Atlas = null!;
            public Texture2D Texture = null!;
            public Color[] Pixels = Array.Empty<Color>();
        }

        private readonly record struct ResolvedSprite(TitleBSprite Sprite, Color[] Pixels);

        private readonly record struct PlacedSprite(
            string Label,
            Color[] Pixels,
            int Width,
            int Height,
            int X,
            int Y);

        protected override void LoadImages(string filePath)
        {
            byte[] file = File.ReadAllBytes(filePath);
            IReadOnlyList<TitleBLoadEntry> entries = TitleBLoader.ReadLoadEntries(file);
            if (entries.Count == 0)
                return;

            var resources = new List<DecodedResource>(3);
            AddIndexedImage(file, entries, 0, 1, "source background atlas 320x240 8bpp", resources);
            AddIndexedImage(file, entries, 2, 3, "source logo and ui atlas 256x256 8bpp", resources);
            AddIndexedImage(file, entries, 4, 5, "source memcard status messages atlas 256x128 4bpp lzss", resources);
            AddSpriteImages(file, entries, resources);
        }

        private void AddIndexedImage(
            byte[] file,
            IReadOnlyList<TitleBLoadEntry> entries,
            int imageIndex,
            int clutIndex,
            string label,
            List<DecodedResource> resources)
        {
            try
            {
                TitleBAtlas atlas = TitleBLoader.DecodeAtlas(file, entries, imageIndex, clutIndex);
                if (atlas == null)
                    return;

                var texture = PsxTextureFactory.CreateTexture(GraphicsDevice, atlas.Image);

                Images.Add((label, texture));

                var pixels = new Color[texture.Width * texture.Height];
                texture.GetData(pixels);
                resources.Add(new DecodedResource
                {
                    Atlas = atlas,
                    Texture = texture,
                    Pixels = pixels
                });
            }
            catch { }
        }

        private void AddSpriteImages(byte[] file, IReadOnlyList<TitleBLoadEntry> entries, List<DecodedResource> resources)
        {
            if (resources.Count == 0 || file.Length < 8)
                return;

            var finalSprites = new List<PlacedSprite>();

            foreach (TitleBSpriteGroup group in TitleBLoader.ReadSpriteGroups(file, entries))
            {
                int groupIndex = group.Index;
                IReadOnlyList<TitleBSprite> rawSprites = group.Sprites;
                int spriteCount = rawSprites.Count;

                string groupName = groupIndex < KnownGroupNames.Length
                    ? KnownGroupNames[groupIndex]
                    : $"group {groupIndex}";

                var groupSprites = new List<PlacedSprite>(spriteCount);

                foreach (int spriteIndex in GetSpriteDrawOrder(groupIndex, spriteCount))
                {
                    TitleBSprite sprite = rawSprites[spriteIndex];

                    if (!TryResolveSprite(sprite, resources, out ResolvedSprite resolved))
                        continue;

                    (int finalX, int finalY) = GetFinalScreenPosition(groupIndex, resolved.Sprite);
                    string spriteLabel =
                        $"group {groupIndex} {groupName} sprite {spriteIndex} {resolved.Sprite.Width}x{resolved.Sprite.Height} at {finalX},{finalY}";

                    var placed = new PlacedSprite(
                        spriteLabel,
                        resolved.Pixels,
                        resolved.Sprite.Width,
                        resolved.Sprite.Height,
                        finalX,
                        finalY);

                    groupSprites.Add(placed);
                    finalSprites.Add(placed);
                    Images.Add((spriteLabel, CreateTexture(placed.Pixels, placed.Width, placed.Height)));
                }

                if (groupSprites.Count == 0)
                    continue;

                string compositeLabel = $"group {groupIndex} {groupName} composite";
                Images.Add((compositeLabel, CreateCroppedCompositeTexture(groupSprites)));
            }

            if (finalSprites.Count > 0)
            {
                Texture2D finalComposite = CreateCanvasTexture(finalSprites, FinalScreenWidth, FinalScreenHeight);
                Images.Insert(0, ($"final title screen composite {FinalScreenWidth}x{FinalScreenHeight}", finalComposite));
            }
        }

        private static bool TryResolveSprite(TitleBSprite sprite, List<DecodedResource> resources, out ResolvedSprite resolved)
        {
            resolved = default;

            var atlases = new List<TitleBAtlas>(resources.Count);
            foreach (DecodedResource resource in resources)
                atlases.Add(resource.Atlas);

            if (!TitleBLoader.TryResolveSprite(sprite, atlases, out TitleBSpriteSource source))
                return false;

            DecodedResource owner = resources[atlases.IndexOf(source.Atlas)];
            Color[] pixels = ExtractPixels(owner, source.X, source.Y, sprite.Width, sprite.Height);
            resolved = new ResolvedSprite(sprite, pixels);
            return true;
        }

        private static Color[] ExtractPixels(DecodedResource resource, int sourceX, int sourceY, int width, int height)
        {
            var pixels = new Color[width * height];
            int copyWidth = Math.Max(0, Math.Min(width, resource.Texture.Width - sourceX));
            int copyHeight = Math.Max(0, Math.Min(height, resource.Texture.Height - sourceY));

            for (int y = 0; y < copyHeight; y++)
            {
                int sourceIndex = (sourceY + y) * resource.Texture.Width + sourceX;
                int destIndex = y * width;
                Array.Copy(resource.Pixels, sourceIndex, pixels, destIndex, copyWidth);
            }

            return pixels;
        }

        private static (int X, int Y) GetFinalScreenPosition(int groupIndex, TitleBSprite sprite)
        {
            return groupIndex switch
            {
                1 => (255 + sprite.LocalX, sprite.LocalY),
                3 when sprite.LocalX > 0 => (sprite.LocalX - 1, sprite.LocalY),
                _ => (sprite.LocalX, sprite.LocalY)
            };
        }

        private static IEnumerable<int> GetSpriteDrawOrder(int groupIndex, int spriteCount)
        {
            if (groupIndex == 2 && spriteCount == 4)
            {
                yield return 1;
                yield return 0;
                yield return 2;
                yield return 3;
                yield break;
            }

            for (int i = 0; i < spriteCount; i++)
                yield return i;
        }

        private Texture2D CreateCroppedCompositeTexture(List<PlacedSprite> sprites)
        {
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;

            foreach (PlacedSprite sprite in sprites)
            {
                minX = Math.Min(minX, sprite.X);
                minY = Math.Min(minY, sprite.Y);
                maxX = Math.Max(maxX, sprite.X + sprite.Width);
                maxY = Math.Max(maxY, sprite.Y + sprite.Height);
            }

            int width = Math.Max(1, maxX - minX);
            int height = Math.Max(1, maxY - minY);
            var pixels = new Color[width * height];

            foreach (PlacedSprite sprite in sprites)
            {
                int destX = sprite.X - minX;
                int destY = sprite.Y - minY;
                BlitNonTransparent(
                    sprite.Pixels,
                    sprite.Width,
                    sprite.Height,
                    pixels,
                    width,
                    height,
                    destX,
                    destY);
            }

            return CreateTexture(pixels, width, height);
        }

        private Texture2D CreateCanvasTexture(List<PlacedSprite> sprites, int width, int height)
        {
            var pixels = new Color[width * height];

            foreach (PlacedSprite sprite in sprites)
            {
                BlitNonTransparent(
                    sprite.Pixels,
                    sprite.Width,
                    sprite.Height,
                    pixels,
                    width,
                    height,
                    sprite.X,
                    sprite.Y);
            }

            return CreateTexture(pixels, width, height);
        }

        private Texture2D CreateTexture(Color[] pixels, int width, int height)
        {
            var texture = new Texture2D(GraphicsDevice, width, height, false, SurfaceFormat.Color);
            texture.SetData(pixels);
            return texture;
        }

        private static void BlitNonTransparent(
            Color[] source,
            int sourceWidth,
            int sourceHeight,
            Color[] destination,
            int destinationWidth,
            int destinationHeight,
            int destX,
            int destY)
        {
            for (int y = 0; y < sourceHeight; y++)
            {
                int targetY = destY + y;
                if (targetY < 0 || targetY >= destinationHeight)
                    continue;

                int sourceRow = y * sourceWidth;
                int destinationRow = targetY * destinationWidth;
                for (int x = 0; x < sourceWidth; x++)
                {
                    int targetX = destX + x;
                    if (targetX < 0 || targetX >= destinationWidth)
                        continue;

                    Color pixel = source[sourceRow + x];
                    if (pixel.A == 0)
                        continue;

                    destination[destinationRow + targetX] = pixel;
                }
            }
        }
    }
}
