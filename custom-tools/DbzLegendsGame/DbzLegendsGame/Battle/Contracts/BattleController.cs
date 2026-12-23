using System.Text.Json.Serialization;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>Who directs the active fighter of a team. The AI directs all the other fighters.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<BattleController>))]
public enum BattleController
{
    Player1,
    Player2,
    Ai,
}
