using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Audio;
using CasaEngine.Framework.Audio.Mixing;
using DbzLegendsConverter;
using MGUI.Core.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json.Linq;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>セーブ and ロード of the options screen, on a real file of the player: openspec, player-settings-save.</summary>
public sealed class OptionsMessagesTests : IDisposable
{
    private const double Frame = 1 / 60.0;
    private const string Difficulty = "game.difficulty";

    private readonly string _output = Path.Combine(Path.GetTempPath(), $"dbz-options-messages-{Guid.NewGuid():N}");
    private readonly string _previousProjectPath = EngineEnvironment.ProjectPath;
    private readonly ScreenHost _host;
    private readonly MGWindow _options;

    public OptionsMessagesTests()
    {
        ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.SelectExe))!);
        ProjectWriter.Write(_output, TitleScreenSource.Read(inputs.TitleBPath), TitleExeConstants.Read(inputs.TitleExePath),
            OptionsScreenSource.Read(inputs.UsagiBPath, SelectExeConstants.Read(inputs.SelectExePath)),
            BootExeConstants.Read(inputs.BootExePath), MenuMusicSource.Read(inputs.MenuMusicPath), ModeSelectSourceTests.Read());
        _host = new ScreenHost(_output, Path.Combine(_output, "player"));
        _options = _host.Window(_host.Open(OptionsScreenUiWriter.ScreenName));
        for (int i = 0; i < 40; i++)
            _host.Step(Frame);

        // Up from the first row: 設定, on セーブ.
        Press(Keys.Up);
        Assert.Equal("rowSaveLoad", FocusedName);
    }

    public void Dispose()
    {
        _host.Dispose();
        EngineEnvironment.ProjectPath = _previousProjectPath;
        EditorAssetCatalogService.Clear();
        Directory.Delete(_output, recursive: true);
    }

    private string? FocusedName => (_host.Desktop.FocusedKeyboardHandler as MGElement)?.Name;

    private float Opacity(string element) => _options.GetElementByName(element).Opacity;

    private void Press(Keys key)
    {
        _host.Step(Frame, key);
        _host.Step(Frame);
    }

    /// <summary>Confirms the row, and gives how long the message stays.</summary>
    private double Confirm(string message)
    {
        _host.Step(Frame, Keys.Enter);
        _host.Step(Frame);
        Assert.Equal(1, Opacity(message));
        Assert.True(_host.Top.IsCommandSuspended);

        TimeSpan start = _host.Time;
        while (Opacity(message) > 0)
        {
            _host.Step(Frame);
            Assert.True((_host.Time - start).TotalSeconds < 2, "The message stays.");
        }

        return (_host.Time - start).TotalSeconds;
    }

    private void Load()
    {
        Press(Keys.Right);
        Assert.InRange(Confirm(OptionsMessages.LoadingElement), 0.2, 0.3);
    }

    private void WriteFile(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_host.SettingsFile)!);
        File.WriteAllText(_host.SettingsFile, text);
    }

    // The message stays until Cancel, and gives the rows back as they were.
    private void AssertMessageThenCancel(string screen)
    {
        Assert.Equal(screen, _host.TopName);
        // The engine gives a screen its default focus on the third frame.
        for (int i = 0; i < 3; i++)
            _host.Step(Frame);
        Assert.Equal("cancel", FocusedName);

        foreach (Keys key in new[] { Keys.Down, Keys.Up, Keys.Left, Keys.Right, Keys.Enter })
            Press(key);
        Assert.Equal(screen, _host.TopName);
        Assert.Equal("cancel", FocusedName);

        Press(Keys.Escape);
        for (int i = 0; i < 3; i++)
            _host.Step(Frame);
        Assert.Equal(OptionsScreenUiWriter.ScreenName, _host.TopName);
        Assert.False(_host.Top.IsCommandSuspended);
        Press(Keys.Up);
        Assert.Equal("rowButtons", FocusedName);
    }

    [Fact]
    public void Save_shows_its_message_half_a_second_then_writes_every_setting_and_nothing_else()
    {
        _host.Settings.SetValue("audio.output", "mono");
        _host.Settings.SetValue(Difficulty, "potara");

        Assert.InRange(Confirm(OptionsMessages.SavingElement), 0.45, 0.55);

        Assert.Equal(OptionsScreenUiWriter.ScreenName, _host.TopName);
        var file = JObject.Parse(File.ReadAllText(_host.SettingsFile));
        Assert.True(JToken.DeepEquals(JObject.Parse("""{ "settings": { "audio.output": "mono", "game.difficulty": "potara" } }"""), file), file.ToString());

        // The next launch.
        _host.StartSettings();
        Assert.Equal(("mono", "potara"), (_host.Settings.GetValue("audio.output"), _host.Settings.GetValue(Difficulty)));
    }

    [Fact]
    public void Nothing_is_written_while_the_message_shows()
    {
        _host.Step(Frame, Keys.Enter);
        for (int i = 0; i < 20; i++)
            _host.Step(Frame);

        Assert.Equal(1, Opacity(OptionsMessages.SavingElement));
        Assert.False(File.Exists(_host.SettingsFile));
    }

    [Fact]
    public void Save_that_fails_says_so_and_keeps_the_file()
    {
        WriteFile("""{ "settings": { "game.difficulty": "super" } }""");
        using (new FileStream(_host.SettingsFile, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Confirm(OptionsMessages.SavingElement);
            AssertMessageThenCancel(OptionsMessages.SaveFailedScreen);
        }

        Assert.Equal("""{ "settings": { "game.difficulty": "super" } }""", File.ReadAllText(_host.SettingsFile));
    }

    [Fact]
    public void Load_gives_the_values_of_the_file_back_and_shows_them()
    {
        WriteFile("""{ "settings": { "audio.output": "mono", "game.difficulty": "normal" } }""");
        _host.Settings.SetValue(Difficulty, "super");

        Load();

        Assert.Equal(OptionsScreenUiWriter.ScreenName, _host.TopName);
        Assert.Equal("normal", _host.Settings.GetValue(Difficulty));
        Assert.Equal(Visibility.Visible, _options.GetElementByName("normalChoice").Visibility);
        Assert.Equal(Visibility.Hidden, _options.GetElementByName("superChoice").Visibility);
        Assert.Equal(Visibility.Visible, _options.GetElementByName("monoChoice").Visibility);
    }

    [Fact]
    public void Load_without_a_file_says_so_and_changes_nothing()
    {
        _host.Settings.SetValue(Difficulty, "super");

        Load();
        AssertMessageThenCancel(OptionsMessages.NoFileScreen);

        Assert.Equal("super", _host.Settings.GetValue(Difficulty));
    }

    [Theory]
    [InlineData("{ \"settings\": { \"audio.output\": \"mono\", ")]
    [InlineData("""{ "settings": { "audio.output": "mono", "game.difficulty": "impossible" } }""")]
    public void Load_of_a_damaged_file_says_so_and_changes_nothing(string text)
    {
        WriteFile(text);
        _host.Settings.SetValue(Difficulty, "super");

        Load();
        AssertMessageThenCancel(OptionsMessages.LoadFailedScreen);

        Assert.Equal(("stereo", "super"), (_host.Settings.GetValue("audio.output"), _host.Settings.GetValue(Difficulty)));
    }

    [Theory]
    [InlineData(null, "normal")]
    [InlineData("""{ "settings": { "game.difficulty": "potara" } }""", "potara")]
    [InlineData("not json", "normal")]
    public void The_file_is_read_at_startup_and_a_damaged_one_leaves_the_defaults(string? text, string expected)
    {
        if (text != null)
            WriteFile(text);

        _host.StartSettings();

        Assert.Equal(expected, _host.Settings.GetValue(Difficulty));
        Assert.Equal("stereo", _host.Settings.GetValue("audio.output"));
        Assert.Equal(OptionsScreenUiWriter.ScreenName, _host.TopName);
    }

    // Rendered with the mixer of the engine, on a sound that is in the left channel only.
    [Fact]
    public void Mono_gives_two_identical_channels_at_once_and_after_the_next_launch()
    {
        var samples = new short[48000 * 2];
        for (int i = 0; i < samples.Length; i += 2)
            samples[i] = 16384;

        (AudioService audio, OfflineSound output) = OfflineSound.Start();
        using AudioService disposed = audio;
        _host.StartSettings(audio);
        audio.PlayClip(new PcmAudioClip(samples, 48000, 2), AudioBusNames.Music, AudioVoiceParameters.Default);

        void AssertMono()
        {
            float[] block = output.Render(audio);
            Assert.True(block[0] > 0.1f);
            Assert.All(block.Chunk(2), frame => Assert.Equal(frame[0], frame[1]));
        }

        float[] stereo = output.Render(audio);
        Assert.True(stereo[0] > 0.1f);
        Assert.Equal(0, stereo[1]);

        // From 設定 down to 音楽, then モノラル.
        Press(Keys.Down);
        Assert.Equal("rowMusic", FocusedName);
        Press(Keys.Right);
        AssertMono();

        Press(Keys.Up);
        Confirm(OptionsMessages.SavingElement);
        audio.OutputMode = AudioOutputMode.Stereo;
        Assert.Equal(0, output.Render(audio)[1]);
        _host.StartSettings(audio);
        AssertMono();
    }

    // The two layers of the messages are over the rows all the time, unseen.
    [Fact]
    public void A_click_reaches_the_row_under_the_messages()
    {
        Point row = _options.GetElementByName("rowSaveLoad").LayoutBounds.Center;
        _host.Click(row, Frame);

        Assert.Equal(1, Opacity(OptionsMessages.SavingElement));
    }

    [Fact]
    public void The_images_of_a_message_stand_where_the_game_draws_them()
    {
        MGWindow window = _host.Window(_host.Open(OptionsMessages.NoFileScreen));
        _host.Step(Frame);
        _host.Step(Frame);

        Assert.Equal(
            new[] { new Rectangle(80, 100, 168, 16), new Rectangle(116, 116, 88, 16), new Rectangle(96, 140, 136, 16) },
            window.TraverseVisualTree<MGImage>().Select(image => image.LayoutBounds));
        MGBorder veil = Assert.Single(window.GetElementByName("message").GetChildren().OfType<MGBorder>());
        Assert.Equal(new Rectangle(0, 0, 320, 240), veil.LayoutBounds);
        Assert.Equal(0.5f, veil.Opacity);
    }
}
