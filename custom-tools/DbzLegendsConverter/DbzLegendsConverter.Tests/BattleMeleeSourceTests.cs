using System.Text.Json;
using System.Text.Json.Nodes;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Tests;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class BattleMeleeSourceTests
{
    private static readonly string VsExe = GameData.File(ConverterInputs.VsExe);
    private static readonly double StepsPerSecond = VsExeConstants.Read(VsExe).FramesPerSecond;
    private static readonly BattleMeleeSource Source = BattleMeleeSource.Read(VsExe, StepsPerSecond);

    [Fact]
    public void The_disc_gives_the_common_values_that_the_rules_are_tested_with()
        => AssertSame(JsonSerializer.SerializeToNode(MeleeValues.Settings), JsonSerializer.SerializeToNode(Source.Settings), "");

    [Fact]
    public void The_disc_gives_the_values_of_the_first_fighter_that_the_rules_are_tested_with()
        => AssertSame(JsonSerializer.SerializeToNode(MeleeValues.First), JsonSerializer.SerializeToNode(Source.Fighters.Of(1)), "");

    // The document is written by another reader of the disc, in Python.
    [Fact]
    public void The_38_fighters_have_the_values_of_the_reference_document()
    {
        Dictionary<string, Dictionary<int, float[]>> tables = ReadDocument();

        Assert.Equal(Enumerable.Range(1, 38), Source.Fighters.Fighters.Select(fighter => fighter.Number));
        foreach (FighterMeleeStats fighter in Source.Fighters.Fighters)
        {
            Assert.Equal(tables["Ki of each action"][fighter.Number][..10],
                (float[])[.. All(fighter.Ki), fighter.CounterKi, fighter.EscapeKi, fighter.AssistKi]);
            Assert.Equal(tables["Contribution to POWER BALANCE, without the aura"][fighter.Number][..8],
                (float[])[.. All(fighter.Gauge), fighter.CounterGauge]);
            Assert.Equal(tables["Contribution to POWER BALANCE, with the aura"][fighter.Number],
                (float[])[.. All(fighter.AuraGauge)[1..], fighter.AuraCounterGauge]);
        }
    }

    [Fact]
    public void Every_sound_a_battle_can_ask_for_is_converted()
    {
        var sounds = BattleSoundSource.Read(ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!))
            .Sounds.Select(sound => sound.Name).ToHashSet();
        Assert.All(Source.Fighters.Fighters, fighter => Assert.True(fighter.VoiceBank > 0));
        Assert.Empty(BattleSounds.NamesOf(Source.Fighters.Fighters).Except(sounds));
    }

    // docs/BATTLE_SOUND_STUDY.md, part 9.
    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 2)]
    [InlineData(12, 7)]
    [InlineData(18, 27)]
    [InlineData(37, 5)]
    [InlineData(38, 6)]
    public void A_fighter_has_the_voice_bank_of_the_sound_study(int number, int bank)
    {
        FighterMeleeStats fighter = Source.Fighters.Of(number);

        Assert.Equal(bank, fighter.VoiceBank);
        Assert.Equal($"fighter-bank-{bank:D2}-tone-4", fighter.VoiceSoundName(3));
    }

    [Theory]
    [InlineData(0x80102F84u, "0x26")]
    [InlineData(0x80104634u, "0x23")]
    [InlineData(0x80103A48u, "0x19")]
    public void A_changed_attack_is_refused_with_its_state(uint record, string state)
    {
        byte[] file = File.ReadAllBytes(VsExe);
        // The operation of the record.
        file[record - 0x80020000 + 0x800 + 5] = 19;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-melee-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => BattleMeleeSource.Read(modified, StepsPerSecond));
            Assert.Contains(state, exception.Message);
            Assert.Contains(modified, exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }

    private static float[] All(MeleeAttackValues values)
        => [values.Strike, values.LaunchUp, values.LaunchDown, values.LaunchForward, values.RushForward, values.RushClockwise, values.RushCounterclockwise];

    /// <summary>The numbers after the archive, by title and by fighter.</summary>
    private static Dictionary<string, Dictionary<int, float[]>> ReadDocument()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "docs", "FIGHTER_MELEE_TABLES.md")))
            root = Path.GetDirectoryName(root) ?? throw new FileNotFoundException("docs/FIGHTER_MELEE_TABLES.md");

        var tables = new Dictionary<string, Dictionary<int, float[]>>();
        string title = "";
        foreach (string line in File.ReadLines(Path.Combine(root, "docs", "FIGHTER_MELEE_TABLES.md")))
        {
            string[] cells = line.Trim('|').Split('|', StringSplitOptions.TrimEntries);
            if (line.StartsWith("## ", StringComparison.Ordinal))
                tables[title = line[3..]] = [];
            else if (title.Contains("Ki") || title.Contains("POWER"))
            {
                if (cells.Length > 2 && int.TryParse(cells[0], out int number))
                    tables[title][number] = cells[2..].Select(float.Parse).ToArray();
            }
        }

        return tables;
    }

    private static void AssertSame(JsonNode? expected, JsonNode? found, string path)
    {
        switch (expected)
        {
            case JsonObject members:
                Assert.Equal(members.Select(member => member.Key), found!.AsObject().Select(member => member.Key));
                foreach ((string name, JsonNode? value) in members)
                    AssertSame(value, found[name], $"{path}/{name}");
                break;
            case JsonArray items:
                Assert.Equal(items.Count, found!.AsArray().Count);
                for (int i = 0; i < items.Count; i++)
                    AssertSame(items[i], found[i], $"{path}/{i}");
                break;
            case null:
                Assert.True(found is null, path);
                break;
            default:
                double value1 = expected.GetValue<float>(), value2 = found!.GetValue<float>();
                Assert.True(Math.Abs(value1 - value2) <= Math.Abs(value1) * 0.0002, $"{path}: expected {value1}, found {value2}");
                break;
        }
    }
}
