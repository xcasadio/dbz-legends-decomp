using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// The path of the seven dragon balls behind the mode select menu, from RunModeMenu @ 0x800283A0. The balls turn at a
/// steady speed on an ellipse that shrinks to the centre, grows on the other side with its two axes swapped, and starts
/// again once they are out of the screen. This gives the path as a few places in time that a move in a straight line joins.
/// </summary>
/// <remarks>
/// The radius comes back to its start after <see cref="CycleFrames"/> images, but not the angles, and the whole motion of the
/// game would take minutes to repeat. The path here is one cycle: it starts again while no ball is on the screen.
/// </remarks>
public sealed class ModeSelectOrbit
{
    /// <summary>How far, in pixels, a place may be from that of the game.</summary>
    public const float MaxError = 0.5f;

    // A jump takes this part of an image, far less than the time between two images of the screen.
    private const double JumpFrames = 0.001;

    private readonly ModeSelectConstants _constants;
    private readonly Vector2 _halfScreen;
    private readonly float _ballRadius;
    private readonly List<(int Radius, bool IsTall)> _frames = new();
    private readonly SortedSet<int> _jumps = new();

    /// <exception cref="InvalidDataException">The constants do not make a cycle that starts again out of the screen.</exception>
    public ModeSelectOrbit(ModeSelectConstants constants, Point screenSize)
    {
        ArgumentNullException.ThrowIfNull(constants);
        _constants = constants;
        _halfScreen = new Vector2(screenSize.X / 2f, screenSize.Y / 2f);
        _ballRadius = Math.Max(constants.Get("ball.width"), constants.Get("ball.height")) / 2f;

        int start = constants.Get("orbit.startRadius");
        int radius = start;
        bool isTall = false;
        do
        {
            _frames.Add((radius, isTall));
            if (radius < constants.GetDouble(isTall ? "orbit.tallLimit" : "orbit.wideLimit"))
            {
                radius = constants.Get(isTall ? "orbit.tallRadius" : "orbit.wideRadius");
                _jumps.Add(_frames.Count);
            }

            if (radius == 0)
                isTall = !isTall;
            radius += constants.Get("orbit.radiusStep");
            if (_frames.Count > 100 * start)
                throw new InvalidDataException("SELECT.EXE: the balls of the mode menu never come back to their first radius.");
        }
        while (radius != start || isTall);

        CycleFrames = _frames.Count;
        _frames.Add((radius, isTall));
        for (int ball = 0; ball < constants.BallCount; ball++)
        {
            if (!_jumps.SelectMany(jump => new[] { jump - 1, jump }).Append(0).Append(CycleFrames).All(frame => IsOut(Place(ball, frame))))
                throw new InvalidDataException($"SELECT.EXE: ball {ball + 1} of the mode menu is on the screen when it starts again.");
        }
    }

    public int CycleFrames { get; }

    /// <summary>The place of the centre of a ball from the centre of the screen, <paramref name="frame"/> images after the menu is ready.</summary>
    /// <param name="ball">From 0.</param>
    /// <param name="frame">Up to <see cref="CycleFrames"/>.</param>
    public Vector2 Place(int ball, int frame)
    {
        (int radius, bool isTall) = _frames[frame];
        int angle = (_constants.StartAngles[ball] + frame * _constants.Get("orbit.angleStep")) % _constants.Get("orbit.angleCount");
        double scale = radius / _constants.GetDouble("orbit.sineScale");
        double longAxis = _constants.GetDouble("orbit.longAxis");
        double shortAxis = _constants.GetDouble("orbit.shortAxis");
        return new Vector2(
            (float)(-_constants.Sine(angle) * scale * (isTall ? shortAxis : longAxis)),
            (float)(_constants.Cosine(angle) * scale * (isTall ? longAxis : shortAxis)));
    }

    /// <summary>True when nothing of a ball at this place is on the screen.</summary>
    public bool IsOut(Vector2 place)
    {
        float x = Math.Max(Math.Abs(place.X) - _halfScreen.X, 0);
        float y = Math.Max(Math.Abs(place.Y) - _halfScreen.Y, 0);
        return x * x + y * y > _ballRadius * _ballRadius;
    }

    /// <summary>
    /// The places that give the path of a ball, with their time in images. Between two of them the ball goes in a straight
    /// line, no further than <see cref="MaxError"/> from its path while it can be seen.
    /// </summary>
    public IReadOnlyList<(double Frame, Vector2 Place)> Keys(int ball)
    {
        var keys = new List<(double, Vector2)>();
        int from = 0;
        foreach (int jump in _jumps.Append(CycleFrames + 1))
        {
            AddKeys(keys, ball, from, jump - 1);
            if (jump <= CycleFrames)
                keys.Add((jump - JumpFrames, Place(ball, jump - 1)));
            from = jump;
        }

        return keys;
    }

    private void AddKeys(List<(double, Vector2)> keys, int ball, int first, int last)
    {
        keys.Add((first, Place(ball, first)));
        for (int from = first; from < last;)
        {
            int to = from + 1;
            while (to < last && IsLineOnPath(ball, from, to + 1))
                to++;

            keys.Add((to, Place(ball, to)));
            from = to;
        }
    }

    private bool IsLineOnPath(int ball, int from, int to)
    {
        Vector2 start = Place(ball, from);
        Vector2 end = Place(ball, to);
        for (int frame = from + 1; frame < to; frame++)
        {
            Vector2 place = Place(ball, frame);
            Vector2 onLine = Vector2.Lerp(start, end, (frame - from) / (float)(to - from));
            if (Vector2.Distance(place, onLine) > MaxError && !(IsOut(place) && IsOut(onLine)))
                return false;
        }

        return true;
    }
}
