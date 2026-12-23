using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class SceneCommandReaderTests
{
    private static ChBinFile Load(string file) => ChBinLoader.Load(GameData.File(file));

    // Counted by a separate Python decoder, scene_stream_decoder.py on the branch xcasadio/remove-psxram-class, which was
    // itself checked against an execution of the streams. The last number is the sum of the positions of the commands.
    [Theory]
    [InlineData("CH_BIN1/CH_01.BIN", 383, 30, 1247718)]
    [InlineData("CH_BIN1/CH_02.BIN", 780, 28, 5952438)]
    [InlineData("CH_BIN1/CH_03.BIN", 457, 36, 2442476)]
    [InlineData("CH_BIN1/CH_04.BIN", 474, 35, 1802028)]
    [InlineData("CH_BIN1/CH_05.BIN", 457, 29, 2217308)]
    [InlineData("CH_BIN1/CH_06.BIN", 583, 33, 2778506)]
    [InlineData("CH_BIN1/CH_07.BIN", 1277, 30, 5156208)]
    [InlineData("CH_BIN1/CH_09.BIN", 480, 27, 1076852)]
    [InlineData("CH_BIN1/CH_10.BIN", 481, 34, 1422330)]
    [InlineData("CH_BIN1/CH_11.BIN", 2574, 23, 29561528)]
    [InlineData("CH_BIN1/CH_12.BIN", 728, 34, 3523970)]
    [InlineData("CH_BIN1/CH_13.BIN", 418, 32, 1518156)]
    [InlineData("CH_BIN1/CH_14.BIN", 284, 31, 1405934)]
    [InlineData("CH_BIN1/CH_15.BIN", 427, 25, 1188034)]
    [InlineData("CH_BIN1/CH_16.BIN", 1133, 26, 4937818)]
    [InlineData("CH_BIN1/CH_17.BIN", 496, 23, 862928)]
    [InlineData("CH_BIN1/CH_18.BIN", 248, 23, 1266574)]
    [InlineData("CH_BIN1/CH_19.BIN", 756, 33, 3959252)]
    [InlineData("CH_BIN1/CH_20.BIN", 226, 22, 149086)]
    [InlineData("CH_BIN1/CH_21.BIN", 280, 22, 1187952)]
    [InlineData("CH_BIN1/CH_22.BIN", 239, 23, 233276)]
    [InlineData("CH_BIN1/CH_23.BIN", 331, 23, 1333656)]
    [InlineData("CH_BIN1/CH_24.BIN", 711, 24, 1382378)]
    [InlineData("CH_BIN1/CH_25.BIN", 229, 20, 526266)]
    [InlineData("CH_BIN1/CH_26.BIN", 465, 31, 1102178)]
    [InlineData("CH_BIN1/CH_27.BIN", 988, 21, 3684850)]
    [InlineData("CH_BIN1/CH_28.BIN", 6267, 26, 121536546)]
    [InlineData("CH_BIN1/CH_29.BIN", 478, 27, 1344580)]
    [InlineData("CH_BIN2/CH_30.BIN", 516, 27, 1022130)]
    [InlineData("CH_BIN2/CH_31.BIN", 353, 35, 1099932)]
    [InlineData("CH_BIN2/CH_32_1.BIN", 194, 29, 485872)]
    [InlineData("CH_BIN2/CH_32_2.BIN", 199, 30, 499962)]
    [InlineData("CH_BIN2/CH_32_3.BIN", 351, 30, 1080996)]
    [InlineData("CH_BIN2/CH_33.BIN", 1317, 24, 5438470)]
    [InlineData("CH_BIN2/CH_34.BIN", 340, 23, 1346378)]
    [InlineData("CH_BIN2/CH_35.BIN", 374, 24, 1609136)]
    [InlineData("CH_BIN2/CH_36.BIN", 2052, 31, 15718160)]
    [InlineData("CH_BIN2/CH_37.BIN", 5432, 23, 88515270)]
    [InlineData("CH_BIN2/CH_38.BIN", 297, 32, 736410)]
    [InlineData("CH_BIN2/CH_39.BIN", 323, 23, 1597402)]
    [InlineData("CH_BIN2/CH_41.BIN", 635, 31, 2822602)]
    [InlineData("CH_BIN2/CH_42.BIN", 298, 24, 1046672)]
    [InlineData("CH_BIN2/CH_43.BIN", 475, 21, 1567358)]
    [InlineData("CH_BIN2/CH_44.BIN", 1957, 22, 10645326)]
    [InlineData("CH_BIN2/CH_45.BIN", 283, 28, 337742)]
    [InlineData("CH_BIN2/CH_46.BIN", 329, 24, 830208)]
    [InlineData("CH_BIN2/CH_47.BIN", 1478, 25, 15287196)]
    [InlineData("CH_BIN2/CH_48.BIN", 249, 22, 282586)]
    [InlineData("CH_BIN2/CH_49.BIN", 1782, 28, 12733120)]
    [InlineData("CH_BIN2/CH_50.BIN", 2804, 22, 22097276)]
    public void Every_command_of_a_scene_is_read(string file, int commandCount, int kindCount, long offsetSum)
    {
        IReadOnlyDictionary<int, SceneCommand> commands = SceneCommandReader.ReadReachable(Load(file));

        Assert.Equal(commandCount, commands.Count);
        Assert.Equal(kindCount, commands.Values.Select(command => command.Opcode).Distinct().Count());
        Assert.Equal(offsetSum, commands.Keys.Sum(offset => (long)offset));
    }

    [Fact]
    public void An_entry_gives_every_segment_its_primitives_need()
    {
        ChBinFile file = Load("CH_BIN1/CH_01.BIN");

        Assert.Equal(37, file.Entries.Count);
        Assert.Equal(246, file.Entries.Sum(entry => entry.PrimitiveCountLow));
        foreach (ChBinEntry entry in file.Entries.Where(entry => entry.IsRenderable))
        {
            Assert.True(entry.MeshSegments.Sum(segment => segment.CellCount) >= entry.PrimitiveCountLow);
            Assert.True(entry.LightingSegments.Sum(segment => segment.CellCount) >= entry.PrimitiveCountLow);
            Assert.True(entry.VertexSegments.Sum(segment => segment.CellCount) >= entry.PrimitiveCountLow * 4);
        }
    }

    [Theory]
    [InlineData(0x00)]
    [InlineData(0x04)]
    [InlineData(0x24)]
    [InlineData(0x33)]
    public void An_unknown_command_is_refused_with_its_place(byte opcode)
    {
        byte[] file = [0, 0, opcode, 1, 0, 0, 0, 0];

        var exception = Assert.Throws<InvalidDataException>(() => SceneCommandReader.Read(file, 2, "CH_X.BIN"));

        Assert.Contains("CH_X.BIN", exception.Message);
        Assert.Contains("0x2", exception.Message);
    }

    [Fact]
    public void A_command_cut_by_the_end_of_the_file_is_refused()
        => Assert.Throws<InvalidDataException>(() => SceneCommandReader.Read([0x09, 0, 1, 0], 0, "CH_X.BIN"));
}
