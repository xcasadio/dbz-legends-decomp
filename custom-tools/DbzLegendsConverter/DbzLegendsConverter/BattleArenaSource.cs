using PsxTools;

namespace DbzLegendsConverter;

/// <summary>The decoded pictures of one battle arena, as stored in STG\STGxTX.B.</summary>
/// <param name="Number">Arena number, 1 to 8, as in the file name.</param>
/// <param name="Ground">64x64.</param>
/// <param name="Backdrop">128x256: two views, one above the other.</param>
public sealed record BattleArenaSource(int Number, PsxImageDecoder.RgbaImage Ground, PsxImageDecoder.RgbaImage Backdrop)
{
    /// <exception cref="InvalidDataException">A file is not a readable arena file; the message names it.</exception>
    public static IReadOnlyList<BattleArenaSource> ReadAll(ConverterInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var arenas = new BattleArenaSource[VsExeConstants.ArenaCount];
        for (int i = 0; i < arenas.Length; i++)
        {
            int number = i + 1;
            string name = ConverterInputs.ArenaTextures(number);
            byte[] file = File.ReadAllBytes(Path.Combine(inputs.InputDirectory, name));
            IReadOnlyList<StgTxRecord> records = StgTxLoader.ReadRecords(file, name);
            arenas[i] = new BattleArenaSource(
                number, StgTxLoader.DecodeGround(file, records, name), StgTxLoader.DecodeBackdrop(file, records, name));
        }

        return arenas;
    }
}
