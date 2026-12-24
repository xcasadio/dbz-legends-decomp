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
        string input = CopyInputs();

        // FadeInStep is the immediate of `addiu v0,v0,0x8` at 0x800220F0, file offset 0x800 + 0x20F0. The instruction
        // check still passes; 128 / 7 is not whole, so the timeline refuses it.
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.TitleExe));
        Assert.Equal(0x08, exe[0x28F0]);
        exe[0x28F0] = 0x07;
        File.WriteAllBytes(Path.Combine(input, ConverterInputs.TitleExe), exe);

        AssertRefused(input);
    }

    // The limit is one frame after the last toggle; another one would be a wait of its own.
    [Theory]
    [InlineData(0x90)]
    [InlineData(0x92)]
    [InlineData(0x99)]
    public void An_idle_limit_that_is_not_the_end_of_a_blink_is_refused_before_anything_is_written(byte limit)
    {
        string input = CopyInputs();

        // IdleLimitFrames, `slti v0,v0,0x191` at 0x800221B0: file offset 0x29B0.
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.TitleExe));
        Assert.Equal(0x91, exe[0x29B0]);
        exe[0x29B0] = limit;
        File.WriteAllBytes(Path.Combine(input, ConverterInputs.TitleExe), exe);

        AssertRefused(input);
    }

    [Fact]
    public void An_exit_on_another_pad_bit_than_Start_is_refused_before_anything_is_written()
    {
        string input = CopyInputs();

        // StartButtonMask is the immediate of `andi v0,v0,0x800` at 0x80022160, file offset 0x800 + 0x2160: its high
        // byte 0x08 becomes 0x04, the bit 0x400. The instruction check still passes; the Start check refuses it.
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.TitleExe));
        Assert.Equal(0x08, exe[0x2961]);
        exe[0x2961] = 0x04;
        File.WriteAllBytes(Path.Combine(input, ConverterInputs.TitleExe), exe);

        AssertRefused(input);
    }

    // The instruction check only sees the upper half of an instruction and no table, so each of these passes it.
    [Theory]
    [InlineData("SELECT.EXE", 0x8002C6C4, 0x1001)] // the size the gamepad grows to
    [InlineData("SELECT.EXE", 0x8002C750, 0)]      // a step of the button screen
    [InlineData("SELECT.EXE", 0x8002C6DC, 0)]      // the step of the gamepad
    [InlineData("SELECT.EXE", 0x8002062C, 0x20)]   // a row for a button that does not exist
    [InlineData("SELECT.EXE", 0x8002062C, 0x07)]   // two rows for one button
    [InlineData("SELECT.EXE", 0x800343A4, 0x04)]   // two actions with one mask
    [InlineData("SELECT.EXE", 0x8002826C, 0x5000)] // the box behind the messages
    [InlineData("SLPS_003.55", 0x8002166C, 0x21)]  // a mask that is no button
    public void An_executable_with_impossible_values_is_refused_before_anything_is_written(string executable, uint address, int value)
    {
        string input = CopyInputs();
        string path = Path.Combine(input, executable);
        byte[] exe = File.ReadAllBytes(path);
        int offset = (int)(address - BitConverter.ToUInt32(exe, 0x18)) + 0x800;
        BitConverter.GetBytes((ushort)value).CopyTo(exe, offset);
        File.WriteAllBytes(path, exe);

        AssertRefused(input);
    }

    public static TheoryData<string> MenuFiles => new(
        ConverterInputs.UsagiB, ConverterInputs.SelectExe, ConverterInputs.BootExe, ConverterInputs.VsExtB);

    [Theory]
    [MemberData(nameof(MenuFiles))]
    public void A_missing_menu_file_is_named_and_nothing_is_written(string missing)
        => A_missing_arena_file_is_named_and_nothing_is_written(missing);

    [Fact]
    public void A_truncated_result_picture_is_named_and_nothing_is_written()
        => A_truncated_arena_file_is_named_and_nothing_is_written(ConverterInputs.VsExtB);

    [Theory]
    [InlineData(ConverterInputs.MenuMusicSuffix)]
    [InlineData(ConverterInputs.ResultMusicSuffix)]
    public void A_missing_music_track_is_named_and_nothing_is_written(string suffix)
    {
        string input = CopyInputs();
        File.Delete(ConverterInputs.FindTrack(input, suffix));

        (int exitCode, string error, string output) = Convert(input);

        Assert.Equal(Program.ExitMissingInput, exitCode);
        Assert.Contains(suffix, error);
        Assert.False(Directory.Exists(output));
    }

    public static TheoryData<string> BattleArenaFiles => new(ArenaInputs);

    [Theory]
    [MemberData(nameof(BattleArenaFiles))]
    public void A_missing_arena_file_is_named_and_nothing_is_written(string missing)
    {
        string input = CopyInputs();
        File.Delete(Path.Combine(input, missing));

        (int exitCode, string error, string output) = Convert(input);

        Assert.Equal(Program.ExitMissingInput, exitCode);
        Assert.Contains($"'{missing}'", error);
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
        string input = CopyInputs();
        ExeConstant constant = ModeSelectConstants.Table.Single(candidate => candidate.Name == name);
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.SelectExe));
        BinaryPrimitives.WriteUInt16LittleEndian(exe.AsSpan((int)(constant.Address - 0x80020000) + 0x800), (ushort)value);
        File.WriteAllBytes(Path.Combine(input, ConverterInputs.SelectExe), exe);

        (int exitCode, string error, string output) = Convert(input);

        Assert.Equal(Program.ExitInvalidInput, exitCode);
        Assert.Contains(message, error);
        Assert.False(Directory.Exists(output));
    }

    [Theory]
    [MemberData(nameof(BattleArenaFiles))]
    public void A_truncated_arena_file_is_named_and_nothing_is_written(string truncated)
    {
        string input = CopyInputs();
        string path = Path.Combine(input, truncated);
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..0x100]);

        (int exitCode, string error, string output) = Convert(input);

        Assert.Equal(Program.ExitInvalidInput, exitCode);
        Assert.Contains(truncated, error);
        Assert.False(Directory.Exists(output));
    }

    // One archive of each folder, the picture of the shadow, the heads and the display.
    public static TheoryData<string> FighterFiles => new(
        Path.Combine("AT1", "GKN.B"), Path.Combine("AT2", "VGI.B"), ConverterInputs.EffectPicture,
        ConverterInputs.FacePicture, ConverterInputs.BattleHudPicture);

    [Theory]
    [MemberData(nameof(FighterFiles))]
    public void A_missing_fighter_file_is_named_and_nothing_is_written(string missing)
        => A_missing_arena_file_is_named_and_nothing_is_written(missing);

    [Theory]
    [MemberData(nameof(FighterFiles))]
    public void A_truncated_fighter_file_is_named_and_nothing_is_written(string truncated)
        => A_truncated_arena_file_is_named_and_nothing_is_written(truncated);

    // One scene of each folder, and the palettes they share.
    public static TheoryData<string> SceneFiles => new(
        Path.Combine("CH_BIN1", "CH_01.BIN"), Path.Combine("CH_BIN2", "CH_33.BIN"), SuperSceneSource.PaletteFile);

    [Theory]
    [MemberData(nameof(SceneFiles))]
    public void A_missing_scene_file_is_named_and_nothing_is_written(string missing)
        => A_missing_arena_file_is_named_and_nothing_is_written(missing);

    public static TheoryData<string> BattleSoundFiles => new(BattleSoundSource.RequiredFiles);

    [Theory]
    [MemberData(nameof(BattleSoundFiles))]
    public void A_missing_sound_file_is_named_and_nothing_is_written(string missing)
    {
        string input = CopyInputs();
        File.Delete(Path.Combine(input, missing));

        (int exitCode, string error, string output) = Convert(input);

        Assert.Equal(Program.ExitMissingInput, exitCode);
        Assert.Contains($"'{missing}'", error);
        Assert.False(Directory.Exists(output));
    }

    [Fact]
    public void An_invalid_sound_file_is_named_and_nothing_is_written()
    {
        // The sound files of the copy are empty.
        (int exitCode, string error, string output) = Convert(CopyInputs());

        Assert.Equal(Program.ExitInvalidInput, exitCode);
        Assert.Contains(BattleSoundSource.CueFile, error);
        Assert.False(Directory.Exists(output));
    }

    // The first is refused when it is read, the second only when it is played.
    [Theory]
    [InlineData("ABTL.B", "ABTL.B, bank 1: sample 1")]
    [InlineData("BGM.B", "BGM.B, sequence 0: it plays the program 99")]
    public void A_damaged_sound_file_is_named_and_nothing_is_written(string damaged, string message)
    {
        string input = CopyInputs();
        foreach (string name in BattleSoundSource.RequiredFiles)
            File.Copy(GameData.File(name), Path.Combine(input, name), overwrite: true);
        string path = Path.Combine(input, "SOUND", damaged);
        byte[] file = File.ReadAllBytes(path);
        if (damaged == "ABTL.B")
        {
            // The size table follows the tones; its first entry is not used.
            file[0x820 + BitConverter.ToUInt16(file, 0x12) * 512 + 2]++;
        }
        else
        {
            // The first program change of sequence 0: a time of 0, then the event.
            int change = Enumerable.Range(0x5300F, 200).First(i => file[i] == 0 && file[i + 1] >> 4 == 0xC);
            file[change + 2] = 99;
        }

        File.WriteAllBytes(path, file);

        (int exitCode, string error, string output) = Convert(input);

        Assert.Equal(Program.ExitInvalidInput, exitCode);
        Assert.Contains(message, error);
        Assert.False(Directory.Exists(output));
    }

    private static string[] ArenaInputs
        => [ConverterInputs.VsExe, .. Enumerable.Range(1, VsExeConstants.ArenaCount).Select(ConverterInputs.ArenaTextures)];

    private static IEnumerable<string> SceneInputs
        => [.. SuperSceneConstants.Read(GameData.File(ConverterInputs.VsExe)).Scenes.Where(scene => scene.IsUsed).Select(scene => scene.File).Distinct(),
            SuperSceneSource.PaletteFile];

    private string CopyInputs()
    {
        string input = Path.Combine(_root, "data");
        IEnumerable<string> fighters = VsExeConstants.Read(GameData.File(ConverterInputs.VsExe)).FighterFiles.Distinct();
        foreach (string file in ConverterInputs.RequiredFiles.Except(BattleSoundSource.RequiredFiles).Concat(fighters).Union(SceneInputs))
        {
            string target = Path.Combine(input, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(GameData.File(file), target);
        }

        // Read after all the others but the scenes: empty files are enough here, and spare the copy of 130 MB.
        foreach (string file in BattleSoundSource.RequiredFiles)
        {
            string target = Path.Combine(input, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, []);
        }

        // Only the header of the music is read: a tenth of a second of silence is enough.
        string tracks = Path.Combine(input, ConverterInputs.TracksDirectory);
        Directory.CreateDirectory(tracks);
        foreach (string suffix in new[] { ConverterInputs.MenuMusicSuffix, ConverterInputs.ResultMusicSuffix })
            WavFile.Write(Path.Combine(tracks, "disc" + suffix), new short[8820], channelCount: 2, sampleRate: 44100);

        return input;
    }

    /// <summary>
    /// The conversion is refused, and not for the empty sound files of the copy, which it reads after them: they would refuse
    /// inputs that are accepted by mistake.
    /// </summary>
    private void AssertRefused(string input)
    {
        (int exitCode, string error, string output) = Convert(input);

        Assert.Equal(Program.ExitInvalidInput, exitCode);
        Assert.DoesNotContain(BattleSoundSource.CueFile, error);
        Assert.False(Directory.Exists(output));
    }

    private (int ExitCode, string Error, string Output) Convert(string input)
    {
        string output = Path.Combine(_root, "project");
        TextWriter previous = Console.Error;
        var error = new StringWriter();
        Console.SetError(error);
        try
        {
            return (Program.Main(new[] { input, output }), error.ToString(), output);
        }
        finally
        {
            Console.SetError(previous);
        }
    }
}
