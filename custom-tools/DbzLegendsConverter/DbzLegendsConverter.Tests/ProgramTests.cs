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
        CopyInputs(input);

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

    [Fact]
    public void An_exit_on_another_pad_bit_than_Start_is_refused_before_anything_is_written()
    {
        string input = Path.Combine(_root, "data");
        CopyInputs(input);

        // StartButtonMask is the immediate of `andi v0,v0,0x800` at 0x80022160, file offset 0x800 + 0x2160: its high
        // byte 0x08 becomes 0x04, the bit 0x400. The instruction check still passes; the Start check refuses it.
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.TitleExe));
        Assert.Equal(0x08, exe[0x2961]);
        exe[0x2961] = 0x04;
        File.WriteAllBytes(Path.Combine(input, ConverterInputs.TitleExe), exe);

        string output = Path.Combine(_root, "project");
        int exitCode = Program.Main(new[] { input, output });

        Assert.Equal(Program.ExitInvalidInput, exitCode);
        Assert.False(Directory.Exists(output));
    }

    [Theory]
    [InlineData("SUB/USAGI.B")]
    [InlineData("SELECT.EXE")]
    [InlineData("SLPS_003.55")]
    public void A_missing_input_is_refused_before_anything_is_written(string relativePath)
    {
        string input = Path.Combine(_root, "data");
        CopyInputs(input);
        File.Delete(Path.Combine(input, relativePath));

        string output = Path.Combine(_root, "project");
        Assert.Equal(Program.ExitMissingInput, Program.Main(new[] { input, output }));
        Assert.False(Directory.Exists(output));
    }

    [Fact]
    public void A_missing_music_track_is_refused_before_anything_is_written()
    {
        string input = Path.Combine(_root, "data");
        CopyInputs(input);
        File.Delete(ConverterInputs.FindMenuMusic(input));

        string output = Path.Combine(_root, "project");
        Assert.Equal(Program.ExitMissingInput, Program.Main(new[] { input, output }));
        Assert.False(Directory.Exists(output));
    }

    private static void CopyInputs(string input)
    {
        Directory.CreateDirectory(Path.Combine(input, "SUB"));
        foreach (string file in ConverterInputs.RequiredFiles)
            File.Copy(GameData.File(file), Path.Combine(input, file));

        string music = ConverterInputs.FindMenuMusic(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!);
        Directory.CreateDirectory(Path.Combine(input, ConverterInputs.TracksDirectory));
        File.Copy(music, Path.Combine(input, ConverterInputs.TracksDirectory, Path.GetFileName(music)));
    }
}
