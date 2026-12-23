using System.Buffers.Binary;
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

    // The limit is one frame after the last toggle; another one would be a wait of its own.
    [Theory]
    [InlineData(0x90)]
    [InlineData(0x92)]
    [InlineData(0x99)]
    public void An_idle_limit_that_is_not_the_end_of_a_blink_is_refused_before_anything_is_written(byte limit)
    {
        string input = Path.Combine(_root, "data");
        CopyInputs(input);

        // IdleLimitFrames, `slti v0,v0,0x191` at 0x800221B0: file offset 0x29B0.
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.TitleExe));
        Assert.Equal(0x91, exe[0x29B0]);
        exe[0x29B0] = limit;
        File.WriteAllBytes(Path.Combine(input, ConverterInputs.TitleExe), exe);

        string output = Path.Combine(_root, "project");
        Assert.Equal(Program.ExitInvalidInput, Program.Main(new[] { input, output }));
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

    // The upper half of the instruction does not change, so only the use of the value can refuse it.
    [Theory]
    [InlineData("orbit.startRadius", 0x10, "on the screen when it starts again")]
    [InlineData("wall.downStep", 0, "whole number of steps")]
    [InlineData("flash.level2", 0x50, "even steps")]
    [InlineData("panel.tpage", 0x0F, "not in the image of the band")]
    [InlineData("plate.firstY", 0, "not on row 1")]
    public void A_value_the_mode_menu_cannot_use_is_refused_before_anything_is_written(string name, int value, string message)
    {
        string input = Path.Combine(_root, "data");
        CopyInputs(input);
        ExeConstant constant = ModeSelectConstants.Table.Single(candidate => candidate.Name == name);
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.SelectExe));
        BinaryPrimitives.WriteUInt16LittleEndian(exe.AsSpan((int)(constant.Address - 0x80020000) + 0x800), (ushort)value);
        File.WriteAllBytes(Path.Combine(input, ConverterInputs.SelectExe), exe);

        string output = Path.Combine(_root, "project");
        TextWriter console = Console.Error;
        using var error = new StringWriter();
        Console.SetError(error);
        try
        {
            Assert.Equal(Program.ExitInvalidInput, Program.Main(new[] { input, output }));
        }
        finally
        {
            Console.SetError(console);
        }

        Assert.Contains(message, error.ToString());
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
