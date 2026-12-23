using CasaEngine.EditorServices;
using CasaEngine.Framework.UserSettings;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the declaration of the settings the player changes in the options screen (<c>.userSettings</c>), with the defaults
/// SLPS_003.55 writes at boot. The engine keeps the values of the player in a file of its own.
/// </summary>
public static class PlayerSettingsWriter
{
    public const string AssetName = "player-settings";
    public const string RelativePath = AssetName + ".userSettings";

    public const string AudioOutput = "audio.output";
    public const string Difficulty = "game.difficulty";

    /// <summary>The gamepad buttons of each player, which start as those of <see cref="GameInputWriter"/>.</summary>
    public static readonly IReadOnlyList<string> PlayerButtons = new[] { "input.player1", "input.player2" };

    /// <summary>The values of 0x801FF01E, by number.</summary>
    public static readonly IReadOnlyList<string> AudioOutputs = new[] { "stereo", "mono" };

    /// <summary>The values of 0x801FF01C, by number.</summary>
    public static readonly IReadOnlyList<string> Difficulties = new[] { "normal", "super", "potara" };

    public static void Write(BootExeConstants defaults)
    {
        ArgumentNullException.ThrowIfNull(defaults);

        // UserSettingsAsset has no constructor taking its own id, so this id is a new Guid per run, like a texture's.
        var settings = new UserSettingsAsset { Name = AssetName };
        settings.Add(UserSettingDefinition.Choice(AudioOutput, AudioOutputs, AudioOutputs[defaults.AudioOutput],
            engineTarget: "audio.output_mode"));
        settings.Add(UserSettingDefinition.Choice(Difficulty, Difficulties, Difficulties[defaults.Difficulty]));
        for (int player = 0; player < PlayerButtons.Count; player++)
            settings.Add(UserSettingDefinition.InputBindings(PlayerButtons[player], player + 1, OptionsScreenSource.ActionNames));

        EditorAssetWriterService.SaveAsset(RelativePath, settings);
        EditorAssetCatalogService.Add(settings.Id, AssetName, RelativePath);
    }
}
