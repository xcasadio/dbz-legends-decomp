using System.Security.Cryptography;
using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class StgTxLoaderTests
{
    private static string Name(int arena) => $"STG{arena}TX.B";

    private static byte[] ReadFile(int arena) => File.ReadAllBytes(GameData.File(Path.Combine("STG", Name(arena))));

    // SHA-256 of the RGBA bytes given by a separate Python decoder written from the game's loader (VS.EXE @ 0x80061BD8),
    // whose pictures were checked by eye.
    [Theory]
    [InlineData(1, "26D8D789EDE960CF88A0714C1B5886AC3936A629CB142011F80541F1385C8689", "DAEBCA75EFB24BADC9D1BF99F0823840D07D58870A901D2843F59B80FF6596E5")]
    [InlineData(2, "61B3923E243E14CE4B126B8A7EE1EE9117F6ABCF70C03FD45A1239C833E57E75", "43E01C3643DC1B7C1D7FC41CE799E570403215CBEBF884B1C0CE1531B063EED8")]
    [InlineData(3, "D6909CEEBBE15BD24EA30E6A924D99A552EFBF50FFAFA4D3CFF1BE63A7ADA61C", "D4A8DD0B9B8C3B8404EECC68E1CDC084D2E24D9C5D139B9E09913821D65AFB7D")]
    [InlineData(4, "69D864DCA8946A6304C9DDD63968004D3A23EE3E036AB7116FC2EB739A8FE32F", "13B471270C92E21D58AF7F1C6857331A3F8C581B31CFC202D557F7242D044310")]
    [InlineData(5, "AA4B7D4743A31CF0A50BFA6B77D64E4C83756EEEBCB559204AAAEC2B99062E3B", "1273261E3A99C47D674A427CE42FE722D6108A3F8047648D56341A04DB72EF9A")]
    [InlineData(6, "D4C58034715CAAC5C969B4C857AECE1D9E63F655A6EB0FC650E18ACE5C837346", "4A37352738132F88E0B213A761AADF5280210CD08E910F401C24A831CEBF1EAD")]
    [InlineData(7, "424FD6F447AD6400A1BD55EA453A6E71A2CABB70AE576E34091C62C136ECAB6A", "9001CC8E0074C76582706EF2B11FB6254CDEB8BA7B025C8F1933B2EDE56317DC")]
    [InlineData(8, "031CC780262C53B0BD9E6DA8C425C613A2A8B3C433D14EFED5B6E278300DA917", "02168A3C97A064355650F496524CB7A79F9CF95EEF50FA6C950CBC910D4C71D8")]
    public void The_ground_and_the_backdrop_of_each_arena_are_decoded(int arena, string groundSha256, string backdropSha256)
    {
        byte[] file = ReadFile(arena);
        IReadOnlyList<StgTxRecord> records = StgTxLoader.ReadRecords(file, Name(arena));

        PsxImageDecoder.RgbaImage ground = StgTxLoader.DecodeGround(file, records, Name(arena));
        PsxImageDecoder.RgbaImage backdrop = StgTxLoader.DecodeBackdrop(file, records, Name(arena));

        Assert.Equal((64, 64), (ground.Width, ground.Height));
        Assert.Equal((128, 256), (backdrop.Width, backdrop.Height));
        Assert.Equal(groundSha256, Convert.ToHexString(SHA256.HashData(ground.Rgba)));
        Assert.Equal(backdropSha256, Convert.ToHexString(SHA256.HashData(backdrop.Rgba)));
    }

    // The same separate decoder. The groups are those of VS.EXE @ 0x80082720 and 0x80082738.
    [Theory]
    [InlineData(1, 96, 32, "6AA86C4B1B3B2E3EF893165C3EDBFF9B271187A5DF49975812132DB954FF652B")]
    [InlineData(2, 96, 32, "7B80FA6A4AC2AD745434BD2ADD25FC92DDCA95C9A88E907DB9344442824C9EC9")]
    [InlineData(3, 88, 40, "C823ACF292CEA5C2F0F0674B1C9C1387E31C3E483990B3FCA820BE0C57EB917B")]
    [InlineData(4, 96, 32, "6AA86C4B1B3B2E3EF893165C3EDBFF9B271187A5DF49975812132DB954FF652B")]
    [InlineData(5, 96, 32, "7B80FA6A4AC2AD745434BD2ADD25FC92DDCA95C9A88E907DB9344442824C9EC9")]
    [InlineData(6, 96, 32, "6AA86C4B1B3B2E3EF893165C3EDBFF9B271187A5DF49975812132DB954FF652B")]
    [InlineData(7, 88, 40, "B8958FEA345D9503FEFCE0D4A5CB5505199ADD3A77C606148264B818C1B64357")]
    [InlineData(8, 96, 32, "6AA86C4B1B3B2E3EF893165C3EDBFF9B271187A5DF49975812132DB954FF652B")]
    public void The_clouds_of_each_arena_are_decoded(int arena, int width, int height, string sha256)
    {
        byte[] file = ReadFile(arena);
        var group = new SpriteGroupPart(1, width == 96 ? 8 : 0, 0, 0, 0, 0x2E, width, height, 0, SpriteGroupPart.NoScale, SpriteGroupPart.NoScale);

        PsxImageDecoder.RgbaImage clouds = StgTxLoader.DecodeClouds(file, StgTxLoader.ReadRecords(file, Name(arena)), Name(arena), group);

        Assert.Equal((width, height), (clouds.Width, clouds.Height));
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(clouds.Rgba)));
    }

    [Fact]
    public void The_four_records_the_arena_needs_are_images_and_cluts()
    {
        for (int arena = 1; arena <= 8; arena++)
        {
            IReadOnlyList<StgTxRecord> records = StgTxLoader.ReadRecords(ReadFile(arena), Name(arena));

            Assert.False(records.Single(r => (r.VramX, r.VramY) == (704u, 0u)).IsClut);
            Assert.False(records.Single(r => (r.VramX, r.VramY) == (960u, 0u)).IsClut);
            Assert.True(records.Single(r => (r.VramX, r.VramY) == (0u, 482u)).IsClut);
            Assert.True(records.Single(r => (r.VramX, r.VramY) == (0u, 484u)).IsClut);
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(64)]
    [InlineData(1000)]
    public void A_truncated_file_is_refused_with_its_name(int length)
    {
        byte[] file = ReadFile(1)[..length];

        var exception = Assert.Throws<InvalidDataException>(() => StgTxLoader.ReadRecords(file, "STG1TX.B"));

        Assert.Contains("'STG1TX.B'", exception.Message);
    }

    [Fact]
    public void Data_cut_inside_a_compressed_picture_is_refused_with_its_record()
    {
        byte[] file = ReadFile(1);
        IReadOnlyList<StgTxRecord> records = StgTxLoader.ReadRecords(file, Name(1));
        StgTxRecord ground = records.Single(r => (r.VramX, r.VramY) == (704u, 0u));

        var exception = Assert.Throws<InvalidDataException>(
            () => StgTxLoader.DecodeGround(file[..((int)ground.DataOffset + 50)], records, Name(1)));

        Assert.Contains("'STG1TX.B': record ", exception.Message);
        Assert.Contains("(704, 0)", exception.Message);
    }

    [Fact]
    public void An_unknown_kind_is_refused_with_its_record()
    {
        byte[] file = ReadFile(1);
        file[4 + 2 * 28] = 2;

        var exception = Assert.Throws<InvalidDataException>(() => StgTxLoader.ReadRecords(file, Name(1)));

        Assert.Contains("record 2 has the unknown kind 2", exception.Message);
    }

    [Fact]
    public void A_missing_picture_is_refused()
    {
        byte[] file = ReadFile(1);
        var records = StgTxLoader.ReadRecords(file, Name(1)).Where(r => r.VramX != 960).ToList();

        var exception = Assert.Throws<InvalidDataException>(() => StgTxLoader.DecodeBackdrop(file, records, Name(1)));

        Assert.Contains("no record at (960, 0)", exception.Message);
    }
}
