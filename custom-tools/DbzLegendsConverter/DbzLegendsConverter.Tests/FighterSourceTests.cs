using System.Security.Cryptography;
using DbzLegendsConverter;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class FighterSourceTests
{
    private readonly ConverterInputs _inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);

    [Fact]
    public void Each_archive_gives_two_idle_animations_of_the_same_length()
    {
        VsExeConstants constants = VsExeConstants.Read(_inputs.VsExePath);
        IReadOnlyList<FighterSource> fighters = FighterSource.ReadAll(_inputs, constants);

        Assert.Equal(36, fighters.Select(fighter => fighter.Code).Distinct().Count());
        Assert.Equal(36, fighters.Count);
        foreach (FighterSource fighter in fighters)
        {
            Assert.Equal(new[] { "idle-ground", "idle-air" }, fighter.Animations.Take(2).Select(animation => animation.Name));
            Assert.All(fighter.Animations[0].Views, view => Assert.Equal(new[] { 4, 4 }, view.Select(picture => picture.Steps)));
            Assert.All(fighter.Animations[1].Views, view => Assert.Equal(new[] { 2, 2, 2, 2 }, view.Select(picture => picture.Steps)));
        }
    }

    // SHA-256 given by a separate Python decoder; the disc was checked by eye.
    [Fact]
    public void The_shadow_is_a_black_disc_at_50_percent()
    {
        PsxImageDecoder.RgbaImage shadow = FighterSource.ReadShadow(_inputs, VsExeConstants.Read(_inputs.VsExePath));

        Assert.Equal((32, 32), (shadow.Width, shadow.Height));
        Assert.Equal("C4ED30294507E26D02BA91681567B42CC19650F686B5C149638605B1D6A83A49", Convert.ToHexString(SHA256.HashData(shadow.Rgba)));
    }
}
