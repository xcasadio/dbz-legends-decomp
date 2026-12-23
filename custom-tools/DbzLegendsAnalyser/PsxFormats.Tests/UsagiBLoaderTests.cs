using System.Security.Cryptography;
using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class UsagiBLoaderTests
{
    private const int LoadTableFileOffset = 0x800 + 0x2F380;
    private static readonly PsxImageDecoder.PsxImageFormat Opaque4Bpp = new(PsxImageDecoder.PsxPixelMode.Bpp4, Index0Transparent: false);
    private static readonly PsxImageDecoder.PsxImageFormat Opaque8Bpp = new(PsxImageDecoder.PsxPixelMode.Bpp8, Index0Transparent: false);

    private static byte[] ReadSelectExe() => File.ReadAllBytes(GameData.File("SELECT.EXE"));

    private static byte[] ReadUsagiB() => File.ReadAllBytes(GameData.File(Path.Combine("SUB", "USAGI.B")));

    private static IReadOnlyList<UsagiBLoadEntry> ReadTable(byte[] selectExe) =>
        UsagiBLoader.ReadLoadTable(new PsxExeFile(selectExe, "SELECT.EXE"));

    private static UsagiBImages Load() => UsagiBLoader.Load(ReadUsagiB(), ReadTable(ReadSelectExe()));

    // The table the viewer carried by hand before the reader moved to PsxFormats.
    [Fact]
    public void The_load_table_of_select_exe_is_the_one_the_viewer_had()
    {
        Assert.Equal(new UsagiBLoadEntry[]
        {
            new(0x000000, 0x000, 0x100, 0x0A0, 0x0F0),
            new(0x011704, 0x0A0, 0x100, 0x0A0, 0x0F0),
            new(0x0173A8, 0x140, 0x100, 0x0A0, 0x0F0),
            new(0x022934, 0x1E0, 0x100, 0x0A0, 0x0F0),
            new(0x029C04, 0x340, 0x178, 0x02C, 0x048),
            new(0x02A7A8, 0x280, 0x000, 0x040, 0x100),
            new(0x02B594, 0x380, 0x000, 0x080, 0x0F0),
            new(0x031B18, 0x2C0, 0x000, 0x040, 0x100),
            new(0x033BCC, 0x340, 0x128, 0x040, 0x050),
            new(0x034558, 0x340, 0x100, 0x040, 0x028),
            new(0x034C7C, 0x300, 0x000, 0x040, 0x100),
            new(0x036084, 0x300, 0x100, 0x040, 0x0D0),
            new(0x0377E0, 0x340, 0x000, 0x040, 0x100),
            new(0x03A9F8, 0x380, 0x100, 0x040, 0x0C0),
            new(0x03BB1C, 0x280, 0x100, 0x078, 0x0C0),
            new(0x040370, 0x000, 0x1F0, 0x100, 0x010),
            new(0x041314, 0x100, 0x1F0, 0x100, 0x010),
            new(0x042148, 0x3C0, 0x180, 0x040, 0x080),
            new(0x043B18, 0x000, 0x000, 0x000, 0x000),
        }, ReadTable(ReadSelectExe()));
    }

    // SHA-256 of the RGBA pixels the viewer showed before the move: list items 2, 9, 13 and 19.
    [Theory]
    [MemberData(nameof(ViewerImages))]
    public void The_images_are_those_the_viewer_showed(string expectedSha256, Func<UsagiBImages, byte[]> decode)
    {
        Assert.Equal(expectedSha256, Convert.ToHexString(SHA256.HashData(decode(Load()))));
    }

    public static TheoryData<string, Func<UsagiBImages, byte[]>> ViewerImages() => new()
    {
        { "D647623E02876F1B5BB8A6B1549A2A242F24963F8BD919DF911AC66B856396AC", images => images.DecodeEntry(7, Opaque4Bpp, 0x170, 0x1FB).Rgba },
        { "69E0D92A8A7D8B48A14E507A2575B26DE363ED5BF172D068AB10C57E99359135", images => images.DecodeEntry(17, Opaque4Bpp, 0x170, 0x1F6).Rgba },
        { "2E32B9C4B4998428878ED4FC161DF73554FFA3636E4148FB91DC44220CE7B6E1", images => images.DecodeSprite(Opaque8Bpp, 0x1D, 0x00, 0x28, 0x80, 0x50, 0x100, 0x1F1).Rgba },
        { "D2B8BA27678A6E024DA1D5ECFF044B0A53B3D955CA5BFE0CFA7DF59C388C2570", ComposeOptionsBackground },
    };

    // Texture page 0x12 spans the end of entry 0 and the start of entry 1.
    private static byte[] ComposeOptionsBackground(UsagiBImages images)
    {
        PsxImageDecoder.RgbaImage left = images.DecodeSprite(Opaque8Bpp, 0x10, 0, 0, 256, 240, 0, 0x1F0);
        PsxImageDecoder.RgbaImage right = images.DecodeSprite(Opaque8Bpp, 0x12, 0, 0, 256, 240, 0, 0x1F0);
        var canvas = new byte[512 * 240 * 4];
        for (int y = 0; y < 240; y++)
        {
            Array.Copy(left.Rgba, y * 1024, canvas, y * 2048, 1024);
            Array.Copy(right.Rgba, y * 1024, canvas, y * 2048 + 1024, 1024);
        }

        return canvas;
    }

    [Theory]
    [InlineData(0)]                 // the first offset is not 0
    [InlineData(12 + 3)]            // an offset beyond the next one
    [InlineData(12 + 5)]            // a rectangle outside VRAM
    public void A_changed_load_table_is_refused(int tableByte)
    {
        byte[] selectExe = ReadSelectExe();
        selectExe[LoadTableFileOffset + tableByte] = 0x7F;

        Assert.Throws<InvalidDataException>(() => ReadTable(selectExe));
    }

    [Fact]
    public void A_truncated_file_is_refused()
    {
        IReadOnlyList<UsagiBLoadEntry> table = ReadTable(ReadSelectExe());

        Assert.Throws<InvalidDataException>(() => UsagiBLoader.Load(ReadUsagiB()[..0x43000], table));
    }

    [Fact]
    public void A_position_without_colour_table_or_pixels_is_refused()
    {
        UsagiBImages images = Load();

        Assert.Throws<InvalidDataException>(() => images.GetClut(PsxImageDecoder.PsxPixelMode.Bpp4, 0x200, 0x1F0));
        Assert.Throws<InvalidDataException>(() => images.DecodeSprite(Opaque4Bpp, 0x09, 0, 0, 16, 16, 0x170, 0x1FB));
    }

    [Fact]
    public void A_file_that_is_not_an_executable_is_refused()
    {
        Assert.Throws<InvalidDataException>(() => new PsxExeFile(new byte[0x1000], "zeros"));
    }

    [Fact]
    public void An_address_outside_the_text_is_refused()
    {
        var exe = new PsxExeFile(ReadSelectExe(), "SELECT.EXE");

        Assert.Throws<InvalidDataException>(() => exe.Read(exe.TextAddress - 4, 4).ToArray());
        Assert.Throws<InvalidDataException>(() => exe.Read(exe.TextAddress + exe.TextSize - 2, 4).ToArray());
    }
}
