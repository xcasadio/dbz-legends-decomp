using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class ProgramTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"dbz-program-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void A_fade_step_that_does_not_divide_its_distance_is_refused_before_anything_is_written()
    {
        string input = Path.Combine(_root, "data");
        Directory.CreateDirectory(Path.Combine(input, "SUB"));
        File.Copy(GameData.File(ConverterInputs.TitleB), Path.Combine(input, ConverterInputs.TitleB));

        // FadeInStep is the immediate of `addiu v0,v0,0x8` at 0x800220F0, file offset 0x800 + 0x20F0. The instruction
        // check still passes; 128 / 7 is not whole, so the timeline refuses it.
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.TitleExe));
        Assert.Equal(0x08, exe[0x28F0]);
        exe[0x28F0] = 0x07;
        File.WriteAllBytes(Path.Combine(input, ConverterInputs.TitleExe), exe);

        string output = Path.Combine(_root, "project");
        int exitCode = Program.Main(new[] { input, output });

        Assert.Equal(Program.ExitInvalidInput, exitCode);
        Assert.False(Directory.Exists(output));
    }
}
