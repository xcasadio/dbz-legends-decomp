using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PsxTools;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DbzLegendsAnalyser.Viewers
{
    /// <summary>
    /// Viewer for SUB\USAGI.B.
    /// The file is read by <see cref="UsagiBLoader"/>, shared with the CasaEngine converter.
    /// Code-backed USAGI.B uploads are decoded from VRAM-space crops, with a mixed 4bpp/8bpp presentation for the validated views.
    /// </summary>
    public sealed class USAGI_B_View : IAnalyserView
    {
        private const int TileWidthWords = 12;
        private const int TileHeight = 48;
        private const int TileCount = 35;
        private const int TilePixelWidth = TileWidthWords * 4;
        private const int TileByteCount = TileWidthWords * TileHeight * 2;
        private const int TileSheetColumns = 7;
        private const int TileSheetRows = 5;

        /// <summary>A CLUT by its VRAM position. Row and column are relative to its 256-colour bank (entries 15 and 16).</summary>
        private readonly record struct PaletteReference(int ClutX, int ClutY, string SourceLabel)
        {
            public int Row => ClutY & 0x0F;
            public int Column => (ClutX & 0xFF) / 0x10;
        }

        private readonly record struct ChunkPaletteView(
            int ChunkIndex,
            PsxImageDecoder.PsxPixelMode PixelMode,
            PaletteReference Palette,
            string SourceLabel,
            string Description);

        private readonly record struct SpriteUsage(
            int ChunkIndex,
            int Tpage,
            int U,
            int V,
            int Width,
            int Height,
            PsxImageDecoder.PsxPixelMode PixelMode,
            PaletteReference Palette,
            string SourceLabel,
            string Description);

        private readonly record struct CompositePart(
            int Tpage,
            int U,
            int V,
            int Width,
            int Height,
            int DestinationX,
            int DestinationY);

        private readonly record struct CompositeUsage(
            int ChunkIndex,
            int CanvasWidth,
            int CanvasHeight,
            PsxImageDecoder.PsxPixelMode PixelMode,
            PaletteReference Palette,
            string SourceLabel,
            string Description,
            CompositePart[] Parts);

        private sealed class ViewEntry
        {
            public string Label = string.Empty;
            public Func<Texture2D> CreateTexture = null!;
        }

        private static readonly int[] Chunk18ScreenOrder =
        {
            0x00, 0x03, 0x08, 0x09, 0x0D, 0x10, 0x15,
            0x14, 0x12, 0x13, 0x11, 0x01, 0x16, 0x0B,
            0x0E, 0x1A, 0x1B, 0x18, 0x19, 0x17, 0x04,
            0x1C, 0x1D, 0x05, 0x07, 0x0A, 0x0F, 0x1E,
            0x1F, 0x02, 0x06, 0x0C, 0x20, 0x21, 0x22,
        };

        private static readonly PaletteReference[] CodeProvenPalettes =
        {
            new PaletteReference(0x000, 0x1F0, "BuildOptionsScreen tpage 0x10/0x12"),
            new PaletteReference(0x000, 0x1F1, "BuildDemoSaveSlotScreen tpage 0x12/0x13"),
            new PaletteReference(0x000, 0x1F2, "FUN_8002a178 tpage 0x15/0x17"),
            new PaletteReference(0x000, 0x1F3, "BuildSpSaveSlotScreen tpage 0x17/0x18"),
            new PaletteReference(0x000, 0x1F4, "BuildModeMenuScreen tpage 0x1D record 04"),
            new PaletteReference(0x000, 0x1F5, "BuildModeMenuScreen tpage 0x1A dynamic row base"),
            new PaletteReference(0x000, 0x1FD, "BuildModeMenuScreen tpage 0x1A variant A"),
            new PaletteReference(0x000, 0x1FE, "BuildModeMenuScreen tpage 0x1A variant B"),
            new PaletteReference(0x000, 0x1FF, "BuildModeMenuScreen tpage 0x1A variant C"),
            new PaletteReference(0x100, 0x1F0, "BuildModeMenuScreen tpage 0x0E"),
            new PaletteReference(0x100, 0x1F1, "BuildButtonConfigScreen tpage 0x1D"),
            new PaletteReference(0x170, 0x1FA, "BuildModeMenuScreen tpage 0x0A"),
            new PaletteReference(0x170, 0x1FB, "BuildOptionsScreen/BuildButtonConfigScreen tpage 0x0B"),
            new PaletteReference(0x170, 0x1FC, "BuildDemoSaveSlotScreen tpage 0x1D"),
            new PaletteReference(0x170, 0x1FD, "FUN_8002a178 tpage 0x0D"),
            new PaletteReference(0x170, 0x1FE, "BuildSpSaveSlotScreen tpage 0x1C"),
            new PaletteReference(0x170, 0x1F6, "ShowCardMessage tpage 0x1F"),
            new PaletteReference(0x170, 0x1F7, "RunSoundTestScreen tpage 0x1E upper set"),
            new PaletteReference(0x170, 0x1F8, "RunSoundTestScreen tpage 0x1E strips"),
        };

        private static readonly ChunkPaletteView[] ChunkPaletteViews =
        {
            new(4, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x000, 0x1F4, "BuildModeMenuScreen tpage 0x1D record 04"), "BuildModeMenuScreen", "chunk 04 full source sheet with portrait panel and star sprites"),
            new(5, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1FA, "BuildModeMenuScreen tpage 0x0A"), "BuildModeMenuScreen", "chunk 05 full page"),
            new(7, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1FB, "BuildOptionsScreen/BuildButtonConfigScreen tpage 0x0B"), "BuildOptionsScreen", "chunk 07 tilesheet full page"),
            new(9, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1FC, "BuildDemoSaveSlotScreen tpage 0x1D"), "BuildDemoSaveSlotScreen", "chunk 09 full record"),
            new(10, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1FD, "BuildDemoSaveSlotScreen/BuildSpSaveSlotScreen tpage 0x0C"), "BuildDemoSaveSlotScreen", "chunk 10 full page"),
            new(11, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1FE, "BuildSpSaveSlotScreen tpage 0x1C"), "BuildSpSaveSlotScreen", "chunk 11 full page"),
            new(12, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1FD, "FUN_8002a178 tpage 0x0D"), "FUN_8002a178", "chunk 12 full page"),
            new(13, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1F7, "RunSoundTestScreen tpage 0x1E upper set"), "RunSoundTestScreen", "chunk 13 tilesheet palette A"),
            new(13, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1F8, "RunSoundTestScreen tpage 0x1E strips"), "RunSoundTestScreen", "chunk 13 tilesheet palette B"),
            new(17, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1F6, "ShowCardMessage tpage 0x1F"), "ShowCardMessage", "chunk 17 full record palette"),
        };

        private static readonly SpriteUsage[] SpriteUsages =
        {
            new(4, 0x1D, 0x00, 0x78, 0x47, 0x46, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x000, 0x1F4, "BuildModeMenuScreen tpage 0x1D record 04"), "BuildModeMenuScreen", "chunk 04 portrait panel"),
            new(6, 0x0E, 0x09, 0x00, 0x3B, 0xF0, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x100, 0x1F0, "BuildModeMenuScreen repeated strip"), "BuildModeMenuScreen", "chunk 06 repeated strip source"),
            new(6, 0x0E, 0x48, 0x30, 0x7D, 0x60, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x100, 0x1F0, "BuildModeMenuScreen banner sprite"), "BuildModeMenuScreen", "chunk 06 banner crop"),
            new(8, 0x1D, 0x00, 0x28, 0x80, 0x50, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x100, 0x1F1, "BuildButtonConfigScreen tpage 0x1D"), "BuildButtonConfigScreen", "chunk 08 animated card source"),
            new(14, 0x1A, 0x00, 0x00, 0x50, 0x30, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x000, 0x1F5, "BuildModeMenuScreen selector state 0"), "BuildModeMenuScreen", "chunk 14 selector tile state 0"),
            new(14, 0x1A, 0x00, 0x90, 0x50, 0x30, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x000, 0x1FD, "BuildModeMenuScreen tpage 0x1A variant A"), "BuildModeMenuScreen", "chunk 14 selector variant A"),
            new(14, 0x1A, 0x50, 0x90, 0x50, 0x30, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x000, 0x1FE, "BuildModeMenuScreen tpage 0x1A variant B"), "BuildModeMenuScreen", "chunk 14 selector variant B"),
            new(14, 0x1A, 0xA0, 0x90, 0x50, 0x30, PsxImageDecoder.PsxPixelMode.Bpp8, new PaletteReference(0x000, 0x1FF, "BuildModeMenuScreen tpage 0x1A variant C"), "BuildModeMenuScreen", "chunk 14 selector variant C"),
            new(17, 0x1F, 0x00, 0x80, 0x50, 0x10, PsxImageDecoder.PsxPixelMode.Bpp4, new PaletteReference(0x170, 0x1F6, "ShowCardMessage tpage 0x1F"), "ShowCardMessage", "chunk 17 case 5 strip"),
        };

        private static readonly CompositeUsage[] CompositeUsages =
        {
            new(
                0,
                0x200,
                0x0F0,
                PsxImageDecoder.PsxPixelMode.Bpp8,
                new PaletteReference(0x000, 0x1F0, "BuildOptionsScreen tpage 0x10/0x12"),
                "BuildOptionsScreen",
                "512x240 background composite; tpage 0x12 spans the tail of chunk 00 and the head of chunk 01",
                new[]
                {
                    new CompositePart(0x10, 0x00, 0x00, 0x100, 0x0F0, 0x000, 0x000),
                    new CompositePart(0x12, 0x00, 0x00, 0x100, 0x0F0, 0x100, 0x000),
                }),
            new(
                1,
                0x140,
                0x0F0,
                PsxImageDecoder.PsxPixelMode.Bpp8,
                new PaletteReference(0x000, 0x1F1, "BuildDemoSaveSlotScreen tpage 0x12/0x13"),
                "BuildDemoSaveSlotScreen",
                "320x240 background composite",
                new[]
                {
                    new CompositePart(0x12, 0x40, 0x00, 0x040, 0x0F0, 0x000, 0x000),
                    new CompositePart(0x13, 0x00, 0x00, 0x100, 0x0F0, 0x040, 0x000),
                }),
            new(
                2,
                0x140,
                0x0F0,
                PsxImageDecoder.PsxPixelMode.Bpp8,
                new PaletteReference(0x000, 0x1F2, "FUN_8002a178 tpage 0x15/0x17"),
                "FUN_8002a178",
                "320x240 background composite",
                new[]
                {
                    new CompositePart(0x15, 0x00, 0x00, 0x100, 0x0F0, 0x000, 0x000),
                    new CompositePart(0x17, 0x00, 0x00, 0x040, 0x0F0, 0x100, 0x000),
                }),
            new(
                3,
                0x140,
                0x0F0,
                PsxImageDecoder.PsxPixelMode.Bpp8,
                new PaletteReference(0x000, 0x1F3, "BuildSpSaveSlotScreen tpage 0x17/0x18"),
                "BuildSpSaveSlotScreen",
                "320x240 background composite",
                new[]
                {
                    new CompositePart(0x17, 0x40, 0x00, 0x040, 0x0F0, 0x000, 0x000),
                    new CompositePart(0x18, 0x00, 0x00, 0x100, 0x0F0, 0x040, 0x000),
                }),
        };

        private readonly ImageViewer _viewer = new ImageViewer();
        private readonly List<ViewEntry> _entries = new();

        private GraphicsDevice _graphicsDevice = null!;
        private UsagiBImages _images = null!;
        private Texture2D _currentTexture;
        private int _selectedIndex = -1;

        public void Initialize(string filePath, GraphicsDevice graphicsDevice)
        {
            _graphicsDevice = graphicsDevice;

            // The table that describes USAGI.B is in SELECT.EXE, at the root of the disc; USAGI.B is in SUB.
            string discRoot = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(filePath)))!;
            PsxExeFile selectExe = PsxExeFile.Open(Path.Combine(discRoot, "SELECT.EXE"));
            _images = UsagiBLoader.Load(File.ReadAllBytes(filePath), UsagiBLoader.ReadLoadTable(selectExe));

            BuildEntries();

            if (_entries.Count > 0)
                OnItemSelected(0);
        }

        public void Update(GameTime gameTime, Rectangle contentBounds)
        {
            _viewer.Bounds = contentBounds;
            _viewer.Update(gameTime);
        }

        public void Draw(SpriteBatch spriteBatch, Rectangle contentBounds)
        {
            _viewer.Bounds = contentBounds;
            _viewer.Draw(spriteBatch);
        }

        public string[] GetListItems()
            => _entries.Select(static entry => entry.Label).ToArray();

        public void OnItemSelected(int index)
        {
            if (index < 0 || index >= _entries.Count || index == _selectedIndex)
                return;

            Texture2D nextTexture = _entries[index].CreateTexture();

            Texture2D previousTexture = _currentTexture;
            _currentTexture = nextTexture;
            _viewer.Texture = nextTexture;
            _selectedIndex = index;

            previousTexture?.Dispose();
        }

        public void Dispose()
        {
            _currentTexture?.Dispose();
            _currentTexture = null;
            _viewer.Texture = null;
            _entries.Clear();
        }

        private void BuildEntries()
        {
            _entries.Clear();

            foreach (ChunkPaletteView usage in ChunkPaletteViews)
            {
                ChunkPaletteView capturedUsage = usage;
                UsagiBLoadEntry chunk = _images.Entries[capturedUsage.ChunkIndex];
                _entries.Add(new ViewEntry
                {
                    Label =
                        $"[SOURCE] chunk {capturedUsage.ChunkIndex:00} " +
                        $"pal {capturedUsage.Palette.Row:00}:{capturedUsage.Palette.Column:00} " +
                        $"{DescribePixelMode(capturedUsage.PixelMode)} {GetPixelWidth(chunk, capturedUsage.PixelMode)}x{chunk.Height} {capturedUsage.SourceLabel} {capturedUsage.Description}",
                    CreateTexture = () => CreateIndexedChunkTexture(capturedUsage.ChunkIndex, capturedUsage.Palette, capturedUsage.PixelMode),
                });
            }

            foreach (SpriteUsage usage in SpriteUsages)
            {
                SpriteUsage capturedUsage = usage;
                _entries.Add(new ViewEntry
                {
                    Label =
                        $"[USAGE] chunk {capturedUsage.ChunkIndex:00} tpage 0x{capturedUsage.Tpage:X2} " +
                        $"pal {capturedUsage.Palette.Row:00}:{capturedUsage.Palette.Column:00} " +
                        $"{DescribePixelMode(capturedUsage.PixelMode)} {capturedUsage.Width}x{capturedUsage.Height} {capturedUsage.SourceLabel} {capturedUsage.Description}",
                    CreateTexture = () => CreateSpriteUsageTexture(capturedUsage),
                });
            }

            foreach (CompositeUsage usage in CompositeUsages)
            {
                CompositeUsage capturedUsage = usage;
                _entries.Add(new ViewEntry
                {
                    Label =
                        $"[COMPOSITE] chunk {capturedUsage.ChunkIndex:00} " +
                        $"{capturedUsage.CanvasWidth}x{capturedUsage.CanvasHeight} " +
                        $"{DescribePixelMode(capturedUsage.PixelMode)} pal {capturedUsage.Palette.Row:00}:{capturedUsage.Palette.Column:00} " +
                        $"{capturedUsage.SourceLabel} {capturedUsage.Description}",
                    CreateTexture = () => CreateCompositeUsageTexture(capturedUsage),
                });
            }

            for (int chunkIndex = 0; chunkIndex < _images.Entries.Count; chunkIndex++)
            {
                if (UsagiBImages.ClutEntryIndices.Contains(chunkIndex))
                    continue;

                if (chunkIndex == _images.Entries.Count - 1)
                {
                    BuildChunk18Entries();
                    continue;
                }

                if (!ChunkPaletteViews.Any(usage => usage.ChunkIndex == chunkIndex) &&
                    !SpriteUsages.Any(usage => usage.ChunkIndex == chunkIndex) &&
                    !CompositeUsages.Any(usage => usage.ChunkIndex == chunkIndex))
                    BuildInspectionEntries(chunkIndex);
            }
        }

        private void BuildInspectionEntries(int chunkIndex)
        {
            UsagiBLoadEntry chunk = _images.Entries[chunkIndex];
            if (!chunk.HasUploadRect)
                return;

            foreach (PaletteReference palette in CodeProvenPalettes)
            {
                PaletteReference capturedPalette = palette;
                _entries.Add(new ViewEntry
                {
                    Label =
                        $"[INSPECT] chunk {chunkIndex:00} pal {capturedPalette.Row:00}:{capturedPalette.Column:00} " +
                        $"4bpp {GetPixelWidth(chunk, PsxImageDecoder.PsxPixelMode.Bpp4)}x{chunk.Height} {capturedPalette.SourceLabel}",
                    CreateTexture = () => CreateIndexedChunkTexture(chunkIndex, capturedPalette, PsxImageDecoder.PsxPixelMode.Bpp4),
                });
            }
        }

        private void BuildChunk18Entries()
        {
            _entries.Add(new ViewEntry
            {
                Label = "[4bpp] chunk 18 atlas order using FUN_80031e98 per-tile CLUTs",
                CreateTexture = () => CreateChunk18ContactSheet(null),
            });

            _entries.Add(new ViewEntry
            {
                Label = "[4bpp] chunk 18 screen order via g_UsagiChunk18TileIndexMap35",
                CreateTexture = () => CreateChunk18ContactSheet(Chunk18ScreenOrder),
            });
        }

        private Texture2D CreateIndexedChunkTexture(int chunkIndex, PaletteReference palette, PsxImageDecoder.PsxPixelMode pixelMode)
            => PsxTextureFactory.CreateTexture(
                _graphicsDevice, _images.DecodeEntry(chunkIndex, OpaqueFormat(pixelMode), palette.ClutX, palette.ClutY));

        private Texture2D CreateSpriteUsageTexture(SpriteUsage usage)
            => PsxTextureFactory.CreateTexture(
                _graphicsDevice,
                _images.DecodeSprite(
                    OpaqueFormat(usage.PixelMode), usage.Tpage, usage.U, usage.V, usage.Width, usage.Height,
                    usage.Palette.ClutX, usage.Palette.ClutY));

        private static PsxImageDecoder.PsxImageFormat OpaqueFormat(PsxImageDecoder.PsxPixelMode pixelMode)
            => new(pixelMode, Index0Transparent: false);

        private Texture2D CreateCompositeUsageTexture(CompositeUsage usage)
        {
            byte[] canvas = new byte[usage.CanvasWidth * usage.CanvasHeight * 4];
            foreach (CompositePart part in usage.Parts)
            {
                PsxImageDecoder.RgbaImage image = _images.DecodeSprite(
                    OpaqueFormat(usage.PixelMode), part.Tpage, part.U, part.V, part.Width, part.Height,
                    usage.Palette.ClutX, usage.Palette.ClutY);
                Blit(image, canvas, usage.CanvasWidth, usage.CanvasHeight, part.DestinationX, part.DestinationY);
            }

            return PsxTextureFactory.CreateTexture(
                _graphicsDevice, new PsxImageDecoder.RgbaImage(usage.CanvasWidth, usage.CanvasHeight, canvas));
        }

        private Texture2D CreateChunk18ContactSheet(IReadOnlyList<int> tileOrder)
        {
            ReadOnlySpan<byte> decoded = _images.GetData(_images.Entries.Count - 1);
            int expectedByteCount = TileCount * TileByteCount;
            if (decoded.Length < expectedByteCount)
                throw new InvalidDataException("USAGI.B chunk 18 is smaller than the expected tile atlas size.");

            IReadOnlyList<int> effectiveOrder = tileOrder ?? Enumerable.Range(0, TileCount).ToArray();
            int sheetWidth = TileSheetColumns * TilePixelWidth;
            int sheetHeight = TileSheetRows * TileHeight;
            byte[] canvas = new byte[sheetWidth * sheetHeight * 4];

            for (int sheetIndex = 0; sheetIndex < TileCount; sheetIndex++)
            {
                int tileIndex = effectiveOrder[sheetIndex];

                // One CLUT per tile, in the bank at (0x100, 0x1F0) from row 0x0B.
                PsxImageDecoder.PsxClut clut = _images.GetClut(
                    PsxImageDecoder.PsxPixelMode.Bpp4,
                    0x100 + tileIndex % TileSheetColumns * 0x10,
                    0x1F0 + 0x0B + tileIndex / TileSheetColumns);
                PsxImageDecoder.RgbaImage tile = PsxImageDecoder.DecodeToRgba(
                    decoded.Slice(tileIndex * TileByteCount, TileByteCount),
                    new PsxImageDecoder.PsxImageLayout(TileWidthWords, TileHeight),
                    new PsxImageDecoder.PsxImageFormat(PsxImageDecoder.PsxPixelMode.Bpp4),
                    clut);

                int destX = (sheetIndex % TileSheetColumns) * TilePixelWidth;
                int destY = (sheetIndex / TileSheetColumns) * TileHeight;
                Blit(tile, canvas, sheetWidth, sheetHeight, destX, destY);
            }

            return PsxTextureFactory.CreateTexture(
                _graphicsDevice, new PsxImageDecoder.RgbaImage(sheetWidth, sheetHeight, canvas));
        }

        private static int GetPixelWidth(UsagiBLoadEntry chunk, PsxImageDecoder.PsxPixelMode pixelMode)
            => pixelMode switch
            {
                PsxImageDecoder.PsxPixelMode.Bpp4 => chunk.WidthWords * 4,
                PsxImageDecoder.PsxPixelMode.Bpp8 => chunk.WidthWords * 2,
                _ => chunk.WidthWords,
            };

        private static string DescribePixelMode(PsxImageDecoder.PsxPixelMode pixelMode)
            => pixelMode switch
            {
                PsxImageDecoder.PsxPixelMode.Bpp4 => "4bpp",
                PsxImageDecoder.PsxPixelMode.Bpp8 => "8bpp",
                _ => "16bpp",
            };

        private static void Blit(
            PsxImageDecoder.RgbaImage source,
            byte[] destination,
            int destinationWidth,
            int destinationHeight,
            int destX,
            int destY)
        {
            for (int y = 0; y < source.Height; y++)
            {
                int targetY = destY + y;
                if ((uint)targetY >= (uint)destinationHeight)
                    continue;

                Array.Copy(
                    source.Rgba, y * source.Width * 4,
                    destination, (targetY * destinationWidth + destX) * 4,
                    source.Width * 4);
            }
        }
    }
}
