using System.Buffers.Binary;
using System.Security.Cryptography;
using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class FighterArchiveLoaderTests
{
    private static readonly byte[] VsExe = File.ReadAllBytes(GameData.File("VS.EXE"));

    // The sequence counts of design.md (add-fighter-sprite-conversion), 1066 in total. The SHA-256 is given by a separate
    // Python decoder over the idle frames (sequence 0 with delay row 3, then sequence 1 with row 1; views 0 to 4): width,
    // height, x, y, delay and 1 as 16-bit words, then the RGBA bytes.
    [Theory]
    [InlineData("AT1", "BU", 30, "91A0109B3B780D7DE191C39BD4BACB4F1A925ECB4F2F2624C694954630F51672")]
    [InlineData("AT1", "CL", 30, "31E082D3854664DBF9AFEEE710BDDE08D0A3446BD4E9062825D6A31DFA4A966E")]
    [InlineData("AT1", "ETN", 29, "9FE18566DE244CC9C36D76EE25A481FBA332B96203648EA436C378E4C29033AE")]
    [InlineData("AT1", "FZ", 32, "AB3F0282985DBD1E25350765FA4B365BEBBDA94AA9AC786BBB41C239A66AA993")]
    [InlineData("AT1", "GHC", 29, "1573524019D1167042B596B0527BDCCF92462757956107050B99B558FF85512A")]
    [InlineData("AT1", "GHN", 28, "2E268D3F92CD52CF6514FCAB9776072F21444B3AFC240F254A03530E26DD5B18")]
    [InlineData("AT1", "GKN", 31, "B9075F90E66E13BF04C50ACC1CA58EF37DEA5E38252630640C3DE9FF2398954B")]
    [InlineData("AT1", "GSM", 29, "E07C4A8FF8A732D51089B4BBE39BF96B0957CD63802B1BD39FEF720A0A0AA96D")]
    [InlineData("AT1", "GT", 28, "2DD52E3F4DE6E4C94D5CCD5929CC2FC6BC174103814171867175DB617FE66928")]
    [InlineData("AT1", "GX", 35, "33B0971F7E6670B7DD5BF673A414511DA31EA67C429B6F61FAFA8D81956BA07A")]
    [InlineData("AT1", "KL", 28, "40BF0F0CEFE738D97A873D27E14BFAA3F4A0AB0788891E20C594541671FCA721")]
    [InlineData("AT1", "NP", 28, "68354F745D9C3A860F132987C9E0D751DA39EF7BB948452E1A184787FB9EC186")]
    [InlineData("AT1", "PC", 31, "4DCC2711B7CBFCF1838C342C8CA546D596D06270CEDFA17F0D7F0D23FE0B17F7")]
    [InlineData("AT1", "S3", 31, "8C7BB1B13CFC091D0355685EFAC7E6DB2F1F14FF82774024D0819D4999D4A4A9")]
    [InlineData("AT1", "SB", 30, "51C7B05771B1C1277D136090824D69E2D0E517E5C6225E06F5916404818AEF78")]
    [InlineData("AT1", "SIX", 28, "799725DE16BAFBA9F2C149026BB27CB2DC8A1D48C3E623E9AB41BA54DD31DDD2")]
    [InlineData("AT1", "TRC", 28, "1599618C360BDD8A87E3FE4346FF4F4C25AD50F0856D2714D6B902FA0AE604DB")]
    [InlineData("AT1", "TRF", 28, "836C093C60EC941C0B0742C522CC60865804D1D73B373D9FA43E48BFE22BAEA6")]
    [InlineData("AT1", "VGS", 31, "C1F25DD8F525DE9CC35F3ACA794FF0AE45A097DAB3AD95916932A6D2C5C8C0ED")]
    [InlineData("AT2", "BT", 26, "369771F548B8EC2BF29B8A17FBD3BF7088C403E8F66F9906422FE07DEFE222DB")]
    [InlineData("AT2", "DB", 28, "B9BE34C84CC6B04169BDFB1932B9A7F9637EBD2E9A1FFA027A4ACF6EA8C37E6A")]
    [InlineData("AT2", "FB", 29, "59005D93BEE79CD09B1B6A96C822881B8EF933A3B79E80D3994FECF1CB9EDC57")]
    [InlineData("AT2", "GD", 29, "7E2965B11D8A59AE172B59F58CC47236F8964D4CE709AFE7C7ABF21940A3A8B1")]
    [InlineData("AT2", "GES", 28, "9835E809B773899DC5ECF0F85E6C1548F1E003B54E3612A3A2F579315873B81A")]
    [InlineData("AT2", "GKS", 30, "DA4E56DE84136B94A69B855CB40F94E2B9EA3674B6204DEA6DE647BCCC235E6E")]
    [InlineData("AT2", "GW", 28, "A6F8B3F3D5B50D1B321798721729D37BE38EFE9C28AC48A09487558C7D0E359F")]
    [InlineData("AT2", "JR", 29, "E31392CF80CF13C9A6C344A7AF7C14C6DF082649F2FD590572CC4348BFA40627")]
    [InlineData("AT2", "NIN", 31, "0C20AAF63C4C3B602467D05D275D9B066E28F18A68433BBBD6D04BB528037F65")]
    [InlineData("AT2", "RC", 31, "F3BA9D4B43E92AFB260DF88FA30AC22FCD12FF0C0DFEFC1D4B225995C4B43E8D")]
    [InlineData("AT2", "SS", 35, "AA0E869FD4285DA8A423C58BA74B6983B2C1B0C6B2C90C6287663ADF2139266F")]
    [InlineData("AT2", "SVN", 27, "D3344742B4486294FD9E6D5885AA92E3DB1A40DA3CB24E17945B1F8EA4E221DB")]
    [InlineData("AT2", "TRA", 28, "8718370267FEB43F0B0F0D8AD529B4E14E17CC719A8DA94724DC00FFA3B03E54")]
    [InlineData("AT2", "TWN", 31, "4043219B807DB48B20EEFE19D60E470334E629633DA6A1B4CBEDEB9135CD5596")]
    [InlineData("AT2", "VG", 31, "1B5528921B25E0CB10C2A914353EC471D38E7C0B207EF4E2681AF5D4FEBF415C")]
    [InlineData("AT2", "VGI", 31, "C7D5832839348CA8875484C26B4308F4140721D2A6FBCF6B211DC285AB93BF3D")]
    [InlineData("AT2", "VT", 30, "C1B3567992359F8FC1A8B2656A2F7B6B99A5C40C130CABD31BD8B0334450BBF6")]
    public void Each_archive_gives_its_sequences_and_its_idle_frames(string folder, string code, int sequences, string idleSha256)
    {
        FighterArchive archive = Read(folder, code);

        Assert.All(archive.Sequences, view => Assert.Equal(sequences, view.Count));
        for (int i = 0; i < sequences; i++)
        {
            int[] images = archive.Sequences[0][i].Select(frame => frame.Image).ToArray();
            Assert.NotEmpty(images);
            Assert.All(archive.Sequences, view => Assert.Equal(images, view[i].Select(frame => frame.Image)));
        }

        Assert.Equal(0x80102078u, archive.FirstStreamAddress);
        Assert.Equal(archive.FirstStreamAddress, archive.StreamAddress(0));
        Assert.Equal(0x80102100u, archive.StreamAddress(2));
        Assert.Equal(idleSha256, IdleHash(archive));
    }

    [Theory]
    [InlineData("AT1", "BU", 13)]
    [InlineData("AT2", "DB", 4)]
    [InlineData("AT1", "GKN", 0)]
    public void Only_images_of_sequence_7_have_another_size_than_their_group(string folder, string code, int expected)
    {
        FighterArchive archive = Read(folder, code);
        var refused = new HashSet<(int View, FighterFrame Frame)>();
        for (int view = 0; view < FighterArchiveLoader.ViewCount; view++)
        {
            for (int i = 0; i < archive.Sequences[view].Count; i++)
            {
                foreach (FighterFrame frame in archive.Sequences[view][i])
                {
                    try
                    {
                        archive.DecodeImage(view, frame);
                    }
                    catch (InvalidDataException exception)
                    {
                        Assert.Equal(7, i);
                        Assert.Contains($"'{code}.B': entry {view} (images of view {view}), image {frame.Image} has ", exception.Message);
                        refused.Add((view, frame));
                    }
                }
            }
        }

        Assert.Equal(expected, refused.Count);
    }

    [Theory]
    [InlineData(2, "the entry table position")]
    [InlineData(0x1000, "the entry table, entry 0")]
    public void A_truncated_archive_is_refused_with_its_name(int length, string what)
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("AT1", "GKN.B")))[..length];

        var exception = Assert.Throws<InvalidDataException>(() => FighterArchiveLoader.Read(file, VsExe, "GKN.B"));

        Assert.Contains($"'GKN.B': {what} ", exception.Message);
    }

    [Theory]
    [InlineData(0, "entry 0 (images of view 0)")]
    [InlineData(5, "entry 5 (groups)")]
    [InlineData(9, "entry 9 (sequences of view 2)")]
    [InlineData(15, "entry 15 (palette)")]
    public void A_position_outside_the_file_is_refused_with_its_entry(int entry, string what)
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("AT1", "GKN.B")));
        int table = BinaryPrimitives.ReadInt32LittleEndian(file);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(table + entry * sizeof(int)), file.Length);

        var exception = Assert.Throws<InvalidDataException>(() => FighterArchiveLoader.Read(file, VsExe, "GKN.B"));

        Assert.Contains($"'GKN.B': {what} points to 0x{file.Length:X}, outside the file", exception.Message);
    }

    [Fact]
    public void An_address_outside_the_executable_is_refused_with_its_sequence()
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("AT1", "GKN.B")));
        int table = BinaryPrimitives.ReadInt32LittleEndian(file);
        int sequences = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(table + 7 * sizeof(int)));
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(sequences), 0x801FFFFF);

        var exception = Assert.Throws<InvalidDataException>(() => FighterArchiveLoader.Read(file, VsExe, "GKN.B"));

        Assert.Contains("entry 7 (sequences of view 0), sequence 0 points to 0x801FFFFF, outside the executable", exception.Message);
    }

    private static FighterArchive Read(string folder, string code)
        => FighterArchiveLoader.Read(File.ReadAllBytes(GameData.File(Path.Combine(folder, code + ".B"))), VsExe, code + ".B");

    private static string IdleHash(FighterArchive archive)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach ((int sequence, int row) in new[] { (0, 3), (1, 1) })
        {
            for (int view = 0; view < FighterArchiveLoader.ViewCount; view++)
            {
                IReadOnlyList<FighterFrame> frames = archive.Sequences[view][sequence];
                for (int i = 0; i < frames.Count; i++)
                {
                    FighterSpriteGroup group = archive.Group(frames[i].Group);
                    foreach (int value in new[] { group.Width, group.Height, group.LocalX, group.LocalY, archive.Delay(row, i), 1 })
                        hash.AppendData(BitConverter.GetBytes((ushort)value));
                    hash.AppendData(archive.DecodeImage(view, frames[i]).Rgba);
                }
            }
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
