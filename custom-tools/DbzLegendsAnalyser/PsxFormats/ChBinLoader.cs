using System.Collections.Generic;
using System.IO;

namespace PsxTools;

/// <summary>
/// Structural loader for CH_BIN1/2/3 files.
///
/// The loader follows the compact format reference in docs/structure-ch-bin-files.md:
/// - compile-time pointer base 0x801A3800
/// - CHBinMeshEntry = 7 dwords
/// - segment list strides 8 / 16 / 8
/// - AnimStream framed as 0x0000, countdown, words..., 0x0000, next_countdown...
///
/// Every list is read in full. A segment list has no count: it is read until its cells cover the primitives of the entry,
/// as the scene setup does (RenderBattleScene3D, VS.EXE @ 0x800358B8). The commands are read by <see cref="SceneCommandReader"/>.
/// </summary>
public static class ChBinLoader
{
    public const uint CompileTimeBase = 0x801A3800;
    public const uint RuntimeBase = 0x801D2000;

    private const int EntrySize = 0x1C;
    private const int VertexSegmentSize = 0x08;
    private const int MeshSegmentSize = 0x10;
    private const int LightingSegmentSize = 0x08;
    private const int MaxWarningCount = 16;

    public static ChBinFile Load(string filePath)
    {
        string sourceName = Path.GetFileName(filePath);
        return Load(File.ReadAllBytes(filePath), sourceName, filePath);
    }

    public static ChBinFile Load(byte[] data, string sourceName = "buffer", string? sourcePath = null)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Length < 12)
            throw new InvalidDataException("CH_BIN file is too small to contain a header.");

        uint headerWord0 = LE32(data, 0x00);
        ushort relocLoopBound = (ushort)(headerWord0 & 0xFFFF);
        ushort headerFlags = (ushort)(headerWord0 >> 16);

        if (relocLoopBound < 3)
            throw new InvalidDataException($"Invalid reloc_loop_bound: {relocLoopBound}.");

        int headerByteCount = relocLoopBound * 4;
        if (headerByteCount > data.Length)
            throw new InvalidDataException("Header exceeds file length.");

        var warnings = new List<string>();
        var headerSlots = new List<ChBinHeaderSlot>(relocLoopBound);

        for (int slotIndex = 0; slotIndex < relocLoopBound; slotIndex++)
        {
            int slotOffset = slotIndex * 4;
            uint rawValue = LE32(data, slotOffset);
            headerSlots.Add(new ChBinHeaderSlot
            {
                Index = slotIndex,
                ByteOffset = slotOffset,
                RawValue = rawValue,
                IsRuntimeRelocated = slotIndex >= 2 && slotIndex < relocLoopBound,
                FileOffset = GetFileOffsetOrNull(rawValue, data.Length)
            });
        }

        uint entryCountRaw = LE32(data, 0x04);
        uint ptrEntryTable = LE32(data, 0x08);
        if (!TryPointerToFileOffset(ptrEntryTable, data.Length, out int entryTableFileOffset))
            throw new InvalidDataException($"Entry table pointer 0x{ptrEntryTable:X8} is outside the file.");

        int availableEntries = Math.Max(0, (data.Length - entryTableFileOffset) / EntrySize);
        int parsedEntryCount = (int)Math.Min(entryCountRaw, (uint)availableEntries);
        if (parsedEntryCount != entryCountRaw)
        {
            AddWarning(
                warnings,
                $"Entry table truncated: header says {entryCountRaw}, file contains {parsedEntryCount} complete entries.");
        }

        var entries = new List<ChBinEntry>(parsedEntryCount);
        for (int index = 0; index < parsedEntryCount; index++)
        {
            int entryFileOffset = entryTableFileOffset + index * EntrySize;

            uint entryIdPacked = LE32(data, entryFileOffset + 0x00);
            uint primitiveCountPacked = LE32(data, entryFileOffset + 0x04);
            uint unknown0x08 = LE32(data, entryFileOffset + 0x08);
            uint ptrVertexSegmentList = LE32(data, entryFileOffset + 0x0C);
            uint ptrMeshSegmentList = LE32(data, entryFileOffset + 0x10);
            uint ptrLightingSegmentList = LE32(data, entryFileOffset + 0x14);
            uint ptrAnimStream = LE32(data, entryFileOffset + 0x18);

            int? vertexListFileOffset = GetFileOffsetOrNull(ptrVertexSegmentList, data.Length);
            int? meshListFileOffset = GetFileOffsetOrNull(ptrMeshSegmentList, data.Length);
            int? lightingListFileOffset = GetFileOffsetOrNull(ptrLightingSegmentList, data.Length);
            int? animStreamFileOffset = GetFileOffsetOrNull(ptrAnimStream, data.Length);

            if (ptrVertexSegmentList != 0 && !vertexListFileOffset.HasValue)
                AddWarning(warnings, $"Entry E{index:D2}: vertex list pointer 0x{ptrVertexSegmentList:X8} is outside the file.");
            if (ptrMeshSegmentList != 0 && !meshListFileOffset.HasValue)
                AddWarning(warnings, $"Entry E{index:D2}: mesh list pointer 0x{ptrMeshSegmentList:X8} is outside the file.");
            if (ptrLightingSegmentList != 0 && !lightingListFileOffset.HasValue)
                AddWarning(warnings, $"Entry E{index:D2}: lighting list pointer 0x{ptrLightingSegmentList:X8} is outside the file.");
            if (ptrAnimStream != 0 && !animStreamFileOffset.HasValue)
                AddWarning(warnings, $"Entry E{index:D2}: anim stream pointer 0x{ptrAnimStream:X8} is outside the file.");

            int primitiveCount = (int)(primitiveCountPacked & 0xFFFF);
            IReadOnlyList<ChBinVertexSegmentEntry> vertexSegments = ReadSegments<ChBinVertexSegmentEntry>(
                data, vertexListFileOffset, VertexSegmentSize, primitiveCount * 4, TryCreateVertexSegment, static segment => segment.CellCount);
            IReadOnlyList<ChBinMeshSegmentEntry> meshSegments = ReadSegments<ChBinMeshSegmentEntry>(
                data, meshListFileOffset, MeshSegmentSize, primitiveCount, TryCreateMeshSegment, static segment => segment.CellCount);
            IReadOnlyList<ChBinLightingSegmentEntry> lightingSegments = ReadSegments<ChBinLightingSegmentEntry>(
                data, lightingListFileOffset, LightingSegmentSize, primitiveCount, TryCreateLightingSegment, static segment => segment.CellCount);

            AnimReadResult anim = animStreamFileOffset.HasValue
                ? ReadAnimBatches(data, animStreamFileOffset.Value, sourceName)
                : AnimReadResult.Empty;

            entries.Add(new ChBinEntry
            {
                Index = index,
                FileOffset = entryFileOffset,
                EntryIdPacked = entryIdPacked,
                PrimitiveCountPacked = primitiveCountPacked,
                Unknown0x08 = unknown0x08,
                PtrVertexSegmentList = ptrVertexSegmentList,
                PtrMeshSegmentList = ptrMeshSegmentList,
                PtrLightingSegmentList = ptrLightingSegmentList,
                PtrAnimStream = ptrAnimStream,
                VertexListFileOffset = vertexListFileOffset,
                MeshListFileOffset = meshListFileOffset,
                LightingListFileOffset = lightingListFileOffset,
                AnimStreamFileOffset = animStreamFileOffset,
                VertexSegments = vertexSegments,
                MeshSegments = meshSegments,
                LightingSegments = lightingSegments,
                AnimBatches = anim.Batches,
                AnimStreamMarkerValid = anim.MarkerValid
            });
        }

        return new ChBinFile
        {
            SourceName = sourceName,
            SourcePath = sourcePath,
            Data = data,
            RelocLoopBound = relocLoopBound,
            HeaderFlags = headerFlags,
            HeaderByteCount = headerByteCount,
            EntryCount = entryCountRaw,
            PtrEntryTable = ptrEntryTable,
            EntryTableFileOffset = entryTableFileOffset,
            HeaderSlots = headerSlots,
            Entries = entries,
            Warnings = warnings
        };
    }

    public static bool TryPointerToFileOffset(uint compileTimePointer, int fileLength, out int fileOffset)
    {
        if (compileTimePointer < CompileTimeBase)
        {
            fileOffset = -1;
            return false;
        }

        uint delta = compileTimePointer - CompileTimeBase;
        if (delta >= fileLength)
        {
            fileOffset = -1;
            return false;
        }

        fileOffset = (int)delta;
        return true;
    }

    /// <summary>The game counts down before it compares with 0, in 16 bits: a count of 0 is 65536.</summary>
    internal static int CountCells(ushort countX, ushort countY)
        => (int)Math.Min(int.MaxValue, (countX == 0 ? 0x10000L : countX) * (countY == 0 ? 0x10000L : countY));

    private static int? GetFileOffsetOrNull(uint compileTimePointer, int fileLength)
        => TryPointerToFileOffset(compileTimePointer, fileLength, out int fileOffset) ? fileOffset : null;

    private delegate bool SegmentFactory<T>(byte[] data, int offset, int index, out T segment);

    private static IReadOnlyList<T> ReadSegments<T>(
        byte[] data, int? listFileOffset, int size, int neededCells, SegmentFactory<T> create, Func<T, int> countCells)
    {
        var items = new List<T>();
        if (!listFileOffset.HasValue)
            return items;

        for (long cells = 0; cells < neededCells; cells += countCells(items[^1]))
        {
            if (!create(data, listFileOffset.Value + items.Count * size, items.Count, out T segment))
                break;

            items.Add(segment);
        }

        return items;
    }

    private static bool TryCreateVertexSegment(byte[] data, int offset, int index, out ChBinVertexSegmentEntry segment)
    {
        segment = default!;

        if (offset + VertexSegmentSize > data.Length)
            return false;

        uint ptrVertices = LE32(data, offset + 0x00);
        uint countsPacked = LE32(data, offset + 0x04);
        int? dataFileOffset = GetFileOffsetOrNull(ptrVertices, data.Length);
        if (dataFileOffset is null)
            return false;

        segment = new ChBinVertexSegmentEntry
        {
            Index = index,
            FileOffset = offset,
            PtrVertices = ptrVertices,
            DataFileOffset = dataFileOffset,
            CountsPacked = countsPacked
        };
        return true;
    }

    private static bool TryCreateMeshSegment(byte[] data, int offset, int index, out ChBinMeshSegmentEntry segment)
    {
        segment = default!;

        if (offset + MeshSegmentSize > data.Length)
            return false;

        uint ptrPrimitiveIndices = LE32(data, offset + 0x00);
        uint ptrUvTable = LE32(data, offset + 0x04);
        uint ptrColorTable = LE32(data, offset + 0x08);
        uint countsPacked = LE32(data, offset + 0x0C);

        int? primitiveIndicesFileOffset = GetFileOffsetOrNull(ptrPrimitiveIndices, data.Length);
        int? uvTableFileOffset = GetFileOffsetOrNull(ptrUvTable, data.Length);
        int? colorTableFileOffset = GetFileOffsetOrNull(ptrColorTable, data.Length);


        if (primitiveIndicesFileOffset is null
            || uvTableFileOffset is null
            || colorTableFileOffset is null
           )
        {
            return false;
        }

        segment = new ChBinMeshSegmentEntry
        {
            Index = index,
            FileOffset = offset,
            PtrPrimitiveIndices = ptrPrimitiveIndices,
            PrimitiveIndicesFileOffset = primitiveIndicesFileOffset,
            PtrUvTable = ptrUvTable,
            UvTableFileOffset = uvTableFileOffset,
            PtrColorTable = ptrColorTable,
            ColorTableFileOffset = colorTableFileOffset,
            CountsPacked = countsPacked
        };
        return true;
    }

    private static bool TryCreateLightingSegment(byte[] data, int offset, int index, out ChBinLightingSegmentEntry segment)
    {
        segment = default!;

        if (offset + LightingSegmentSize > data.Length)
            return false;

        uint ptrLightingValues = LE32(data, offset + 0x00);
        uint countsPacked = LE32(data, offset + 0x04);
        int? lightingValuesFileOffset = GetFileOffsetOrNull(ptrLightingValues, data.Length);

        if (lightingValuesFileOffset is null)
            return false;

        segment = new ChBinLightingSegmentEntry
        {
            Index = index,
            FileOffset = offset,
            PtrLightingValues = ptrLightingValues,
            LightingValuesFileOffset = lightingValuesFileOffset,
            CountsPacked = countsPacked
        };
        return true;
    }

    /// <summary>Reads the batches in file order, up to the first command that ends the stream.</summary>
    private static AnimReadResult ReadAnimBatches(byte[] data, int streamFileOffset, string sourceName)
    {
        var batches = new List<ChBinAnimBatch>();
        int cursor = streamFileOffset;
        while (cursor + 4 <= data.Length)
        {
            if (LE16(data, cursor) != 0)
                return new AnimReadResult(batches, false);

            var commands = new List<SceneCommand>();
            int position = cursor + 4;
            bool ended = false;
            while (!ended && position + 2 <= data.Length && LE16(data, position) != 0)
            {
                SceneCommand command = SceneCommandReader.Read(data, position, sourceName);
                commands.Add(command);
                position += command.ByteLength;
                ended = command.Opcode == SceneCommandReader.EndStream;
            }

            batches.Add(new ChBinAnimBatch
            {
                Index = batches.Count,
                FileOffset = cursor,
                Countdown = LE16(data, cursor + 2),
                Commands = commands,
                Words = commands.SelectMany(static command => command.Words).ToArray(),
            });
            if (ended)
                break;

            cursor = position;
        }

        return new AnimReadResult(batches, true);
    }

    private static void AddWarning(List<string> warnings, string message)
    {
        if (warnings.Count >= MaxWarningCount)
            return;

        warnings.Add(message);
    }

    private static ushort LE16(byte[] data, int offset) => BitConverter.ToUInt16(data, offset);
    private static uint LE32(byte[] data, int offset) => BitConverter.ToUInt32(data, offset);

    private readonly record struct AnimReadResult(IReadOnlyList<ChBinAnimBatch> Batches, bool MarkerValid)
    {
        public static AnimReadResult Empty { get; } = new(Array.Empty<ChBinAnimBatch>(), true);
    }
}

public sealed class ChBinFile
{
    public string SourceName { get; init; } = string.Empty;
    public string? SourcePath { get; init; }
    public byte[] Data { get; init; } = Array.Empty<byte>();
    public ushort RelocLoopBound { get; init; }
    public ushort HeaderFlags { get; init; }
    public int HeaderByteCount { get; init; }
    public uint EntryCount { get; init; }
    public uint PtrEntryTable { get; init; }
    public int EntryTableFileOffset { get; init; }
    public IReadOnlyList<ChBinHeaderSlot> HeaderSlots { get; init; } = Array.Empty<ChBinHeaderSlot>();
    public IReadOnlyList<ChBinEntry> Entries { get; init; } = Array.Empty<ChBinEntry>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed class ChBinHeaderSlot
{
    public int Index { get; init; }
    public int ByteOffset { get; init; }
    public uint RawValue { get; init; }
    public bool IsRuntimeRelocated { get; init; }
    public int? FileOffset { get; init; }
}

public sealed class ChBinEntry
{
    public int Index { get; init; }
    public int FileOffset { get; init; }

    public uint EntryIdPacked { get; init; }
    public ushort EntryIdLow => (ushort)(EntryIdPacked & 0xFFFF);
    public ushort EntryIdHigh => (ushort)(EntryIdPacked >> 16);
    public byte PartId => (byte)(EntryIdLow & 0xFF);
    public byte GroupId => (byte)(EntryIdLow >> 8);
    public byte EntryFlags => (byte)(EntryIdHigh & 0xFF);
    public byte EntryExtra => (byte)(EntryIdHigh >> 8);

    public uint PrimitiveCountPacked { get; init; }
    public ushort PrimitiveCountLow => (ushort)(PrimitiveCountPacked & 0xFFFF);
    public ushort PrimitiveCountHigh => (ushort)(PrimitiveCountPacked >> 16);
    public bool IsRenderable => PrimitiveCountLow > 0;
    public bool HasAnimation => PtrAnimStream != 0;

    public uint Unknown0x08 { get; init; }
    public ushort Unknown0x08Low => (ushort)(Unknown0x08 & 0xFFFF);
    public ushort Unknown0x08High => (ushort)(Unknown0x08 >> 16);

    public uint PtrVertexSegmentList { get; init; }
    public int? VertexListFileOffset { get; init; }

    public uint PtrMeshSegmentList { get; init; }
    public int? MeshListFileOffset { get; init; }

    public uint PtrLightingSegmentList { get; init; }
    public int? LightingListFileOffset { get; init; }

    public uint PtrAnimStream { get; init; }
    public int? AnimStreamFileOffset { get; init; }

    public IReadOnlyList<ChBinVertexSegmentEntry> VertexSegments { get; init; } = Array.Empty<ChBinVertexSegmentEntry>();
    public IReadOnlyList<ChBinMeshSegmentEntry> MeshSegments { get; init; } = Array.Empty<ChBinMeshSegmentEntry>();
    public IReadOnlyList<ChBinLightingSegmentEntry> LightingSegments { get; init; } = Array.Empty<ChBinLightingSegmentEntry>();
    public IReadOnlyList<ChBinAnimBatch> AnimBatches { get; init; } = Array.Empty<ChBinAnimBatch>();

    public bool AnimStreamMarkerValid { get; init; }
}

public sealed class ChBinVertexSegmentEntry
{
    public int Index { get; init; }
    public int FileOffset { get; init; }
    public uint PtrVertices { get; init; }
    public int? DataFileOffset { get; init; }
    public uint CountsPacked { get; init; }
    public ushort CountX => (ushort)(CountsPacked >> 16);
    public ushort CountY => (ushort)(CountsPacked & 0xFFFF);
    public int CellCount => ChBinLoader.CountCells(CountX, CountY);
}

public sealed class ChBinMeshSegmentEntry
{
    public int Index { get; init; }
    public int FileOffset { get; init; }
    public uint PtrPrimitiveIndices { get; init; }
    public int? PrimitiveIndicesFileOffset { get; init; }
    public uint PtrUvTable { get; init; }
    public int? UvTableFileOffset { get; init; }
    public uint PtrColorTable { get; init; }
    public int? ColorTableFileOffset { get; init; }
    public uint CountsPacked { get; init; }
    public ushort CountX => (ushort)(CountsPacked >> 16);
    public ushort CountY => (ushort)(CountsPacked & 0xFFFF);
    public int CellCount => ChBinLoader.CountCells(CountX, CountY);
}

public sealed class ChBinLightingSegmentEntry
{
    public int Index { get; init; }
    public int FileOffset { get; init; }
    public uint PtrLightingValues { get; init; }
    public int? LightingValuesFileOffset { get; init; }
    public uint CountsPacked { get; init; }
    public ushort CountX => (ushort)(CountsPacked >> 16);
    public ushort CountY => (ushort)(CountsPacked & 0xFFFF);
    public int CellCount => ChBinLoader.CountCells(CountX, CountY);
}

public sealed class ChBinAnimBatch
{
    public int Index { get; init; }
    public int FileOffset { get; init; }

    /// <summary>The number of game steps the batch lasts: its commands run again at each step.</summary>
    public ushort Countdown { get; init; }

    public IReadOnlyList<SceneCommand> Commands { get; init; } = Array.Empty<SceneCommand>();
    public ushort[] Words { get; init; } = Array.Empty<ushort>();
}
