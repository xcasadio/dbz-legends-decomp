using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The last places of a fighter, long enough to know where it was a given time ago.</summary>
internal sealed class PositionHistory(float seconds)
{
    // From the oldest to the newest, with their age.
    private readonly List<(float Age, Vector3 Position)> _places = [];

    /// <summary>Adds the present place.</summary>
    public void Add(Vector3 position) => _places.Add((0, position));

    public void Advance(float elapsed)
    {
        for (int i = 0; i < _places.Count; i++)
            _places[i] = (_places[i].Age + elapsed, _places[i].Position);
        // One place older than the longest question stays, to find the place between two updates.
        while (_places.Count > 1 && _places[1].Age >= seconds)
            _places.RemoveAt(0);
    }

    /// <summary>The place this long ago; the oldest or the newest known one outside of the history.</summary>
    public Vector3 At(float age)
    {
        for (int i = _places.Count - 1; i >= 0; i--)
        {
            (float olderAge, Vector3 older) = _places[i];
            if (olderAge < age)
                continue;
            if (i == _places.Count - 1)
                return older;
            (float newerAge, Vector3 newer) = _places[i + 1];
            return Vector3.Lerp(newer, older, (age - newerAge) / (olderAge - newerAge));
        }

        return _places[0].Position;
    }
}
