using CasaEngine.Framework.UserSettings;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Menus;

/// <summary>The difficulty the player chose in the options screen.</summary>
public static class DifficultySetting
{
    public const string Name = "game.difficulty";

    /// <exception cref="ArgumentException">The project does not declare the setting, or its value is not a difficulty.</exception>
    public static BattleDifficulty Read(UserSettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Parse(settings.GetValue(Name));
    }

    /// <exception cref="ArgumentException">The value is not a difficulty.</exception>
    public static BattleDifficulty Parse(string value) => value switch
    {
        "normal" => BattleDifficulty.Normal,
        "super" => BattleDifficulty.Super,
        "potara" => BattleDifficulty.Potara,
        _ => throw new ArgumentException($"The setting '{Name}' has the value '{value}', which is not a difficulty.", nameof(value)),
    };
}
