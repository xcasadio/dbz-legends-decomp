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

        string output = Path.Combine(_root, "project");
        int exitCode = Program.Main(new[] { input, output });

        Assert.Equal(Program.ExitInvalidInput, exitCode);
        Assert.False(Directory.Exists(output));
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

        string output = Path.Combine(_root, "project");
        int exitCode = Program.Main(new[] { input, output });

        Assert.Equal(Program.ExitInvalidInput, exitCode);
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

    // One archive of each folder, and the picture of the shadow.
    public static TheoryData<string> FighterFiles => new(
        Path.Combine("AT1", "GKN.B"), Path.Combine("AT2", "VGI.B"), ConverterInputs.EffectPicture);

    [Theory]
    [MemberData(nameof(FighterFiles))]
    public void A_missing_fighter_file_is_named_and_nothing_is_written(string missing)
        => A_missing_arena_file_is_named_and_nothing_is_written(missing);

    [Theory]
    [MemberData(nameof(FighterFiles))]
    public void A_truncated_fighter_file_is_named_and_nothing_is_written(string truncated)
        => A_truncated_arena_file_is_named_and_nothing_is_written(truncated);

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

    private string CopyInputs()
    {
        string input = Path.Combine(_root, "data");
        IEnumerable<string> fighters = VsExeConstants.Read(GameData.File(ConverterInputs.VsExe)).FighterFiles.Distinct();
        foreach (string file in (string[])[ConverterInputs.TitleExe, ConverterInputs.TitleB, ConverterInputs.EffectPicture, .. ArenaInputs, .. fighters])
        {
            string target = Path.Combine(input, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(GameData.File(file), target);
        }

        // Read after all the others: empty files are enough here, and spare the copy of 130 MB.
        foreach (string file in BattleSoundSource.RequiredFiles)
        {
            string target = Path.Combine(input, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, []);
        }

        return input;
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
