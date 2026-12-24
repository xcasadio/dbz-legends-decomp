using DbzLegendsGame.Battle;

namespace DbzLegendsConverter;

/// <summary>
/// The animations of the fighters in the super attack scenes of the project. A scene shows the pictures of the archives with a
/// timing of its own: each run of pictures it shows is an animation, shared by the scenes that show the same one. Those at rest
/// are the animations of the fight.
/// </summary>
public sealed class SuperSceneAnimations
{
    /// <param name="Step">When the fighter starts it, in steps from the start of the scene.</param>
    public readonly record struct Cue(int Step, string Animation);

    /// <summary>The sequences the scenes show with the timing of the fight.</summary>
    private static readonly IReadOnlyDictionary<int, string> OfFight = new Dictionary<int, string>
    {
        [0x00] = FighterAnimator.IdleOnGround,
        [0x01] = FighterAnimator.IdleInAir,
        [0x0E] = FighterAnimator.Exhausted,
    };

    private readonly Dictionary<string, FighterMeleeAnimations.Definition> _definitions = [];
    private readonly Dictionary<string, HashSet<string>> _users = [];
    private readonly Dictionary<(int Scene, int Role), IReadOnlyList<Cue>> _cues = [];

    /// <param name="scenes">The scenes of the project.</param>
    /// <param name="fighterFiles">The archive of each character.</param>
    public SuperSceneAnimations(IEnumerable<SuperSceneSource> scenes, IReadOnlyList<string> fighterFiles)
    {
        ArgumentNullException.ThrowIfNull(scenes);
        ArgumentNullException.ThrowIfNull(fighterFiles);
        foreach (SuperSceneSource scene in scenes)
        {
            // Only those who play a scene attack in it; anyone can be its target.
            _cues[(scene.Number, SuperSceneSource.AttackerRole)] = Read(scene.Recording, SuperSceneSource.AttackerRole, scene.Attackers.Select(character => fighterFiles[character - 1]));
            _cues[(scene.Number, SuperSceneSource.TargetRole)] = Read(scene.Recording, SuperSceneSource.TargetRole, fighterFiles);
        }
    }

    public IReadOnlyCollection<FighterMeleeAnimations.Definition> Definitions => _definitions.Values;

    /// <summary>The animations an archive needs.</summary>
    public IReadOnlyList<FighterMeleeAnimations.Definition> DefinitionsOf(string file)
        => _definitions.Values.Where(definition => _users[definition.Name].Contains(file)).ToArray();

    /// <summary>What a role shows during a scene.</summary>
    public IReadOnlyList<Cue> CuesOf(int scene, int role) => _cues[(scene, role)];

    private List<Cue> Read(SceneRecording recording, int role, IEnumerable<string> files)
    {
        string[] users = files.ToArray();
        var cues = new List<Cue>();
        SceneFighterState[] states = recording.Steps.Select(step => step.Fighters[role]
            ?? throw new InvalidOperationException($"'{recording.Name}': nobody plays the role {role}.")).ToArray();
        for (int start = 0, end; start < states.Length; start = end)
        {
            int sequence = states[start].Sequence;
            for (end = start + 1; end < states.Length && states[end].Sequence == sequence;)
                end++;
            if (OfFight.TryGetValue(sequence, out string? atRest))
            {
                cues.Add(new Cue(start, atRest));
                continue;
            }

            foreach ((int first, int length, bool loops) in Parts(states[start..end].Select(static state => state.Picture).ToArray()))
                cues.Add(new Cue(start + first, NameOf(sequence, states.Skip(start + first).Take(length).Select(static state => state.Picture), loops, users)));
        }

        return cues;
    }

    /// <summary>
    /// The animations that show a run of pictures: one that stays on its last picture, or one that starts again, after another
    /// one when the run does not start with it.
    /// </summary>
    public static IEnumerable<(int First, int Length, bool Loops)> Parts(int[] pictures)
    {
        int held = pictures.Length;
        while (held > 1 && pictures[held - 2] == pictures[^1])
            held--;

        (int First, int Period) loop = (held, 0);
        for (int period = 2; period <= pictures.Length / 2 && period < loop.First + loop.Period; period++)
        {
            int first = pictures.Length - period;
            while (first > 0 && pictures[first - 1] == pictures[first - 1 + period])
                first--;
            if (pictures.Length - first >= 2 * period && first + period < loop.First + loop.Period)
                loop = (first, period);
        }

        if (loop.Period == 0)
            return [(0, held, false)];
        return loop.First == 0 ? [(0, loop.Period, true)] : [(0, loop.First, false), (loop.First, loop.Period, true)];
    }

    private string NameOf(int sequence, IEnumerable<int> shown, bool loops, IEnumerable<string> users)
    {
        var pictures = new List<(int Number, int Steps)>();
        foreach (int picture in shown)
        {
            if (pictures.Count > 0 && pictures[^1].Number == picture)
                pictures[^1] = (picture, pictures[^1].Steps + 1);
            else
                pictures.Add((picture, 1));
        }

        string key = $"{sequence}:{loops}:{string.Join(' ', pictures)}";
        if (!_definitions.TryGetValue(key, out FighterMeleeAnimations.Definition? definition))
        {
            string prefix = $"{SuperSceneRoles.AnimationPrefix}{sequence:x2}-";
            string name = prefix + (_definitions.Values.Count(other => other.Name.StartsWith(prefix, StringComparison.Ordinal)) + 1);
            _definitions[key] = definition = new FighterMeleeAnimations.Definition(name, FighterMeleeAnimations.Of(sequence, [.. pictures]), loops);
            _users[name] = [];
        }

        _users[definition.Name].UnionWith(users);
        return definition.Name;
    }
}
