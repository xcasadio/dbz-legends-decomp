using System.Globalization;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The names of the events in the animations of the fighters.</summary>
public static class FighterAnimationEvents
{
    public const string Smoke = "Smoke";
    public const string Dust = "Dust";
    public const string SpeedLines = "SpeedLines";
    public const string AfterimageStart = "AfterimageStart";
    public const string AfterimageEnd = "AfterimageEnd";
    public const string AuraPulse = "AuraPulse";

    private const string VoicePrefix = "Voice";

    /// <summary>A shout of the fighter. An event has nothing but its name, so the number is in it: "Voice3".</summary>
    public static string Voice(int number)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(number);
        return VoicePrefix + number.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The number of the shout, or null when the event is another one.</summary>
    public static int? VoiceNumber(string eventName)
    {
        ArgumentNullException.ThrowIfNull(eventName);
        return eventName.StartsWith(VoicePrefix, StringComparison.Ordinal)
               && int.TryParse(eventName.AsSpan(VoicePrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            ? number
            : null;
    }
}
