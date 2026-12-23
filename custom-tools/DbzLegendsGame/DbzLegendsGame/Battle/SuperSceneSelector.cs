namespace DbzLegendsGame.Battle;

/// <summary>
/// Chooses the scene of a super attack. Each character plays its scenes in turn; both teams share the turn. One selector
/// serves one battle.
/// </summary>
public sealed class SuperSceneSelector(SuperSceneTable table)
{
    private readonly Dictionary<int, int> _turns = [];

    /// <param name="attacker">The number of the character that attacks.</param>
    /// <param name="teammates">The characters of its teammates, in the order of their seats.</param>
    public SuperScene Next(int attacker, IReadOnlyList<int> teammates)
    {
        ArgumentNullException.ThrowIfNull(teammates);
        int same = teammates.TakeWhile(teammate => teammate == attacker).Count();
        SuperSceneGroup? group = table.Groups
            .Where(candidate => candidate.Character == attacker && candidate.Teammates <= same)
            .MaxBy(candidate => candidate.Teammates);
        if (group is not null)
            return table.SceneOf(group.Scene);

        IReadOnlyList<int> scenes = table.CharacterOf(attacker).Scenes;
        int turn = _turns.GetValueOrDefault(attacker);
        _turns[attacker] = (turn + 1) % scenes.Count;
        return table.SceneOf(scenes[turn]);
    }
}
