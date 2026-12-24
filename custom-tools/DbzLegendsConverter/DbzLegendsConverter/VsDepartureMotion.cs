using Microsoft.Xna.Framework;

namespace DbzLegendsConverter;

/// <summary>
/// The departure for the battle, FUN_8002cc04 @ 0x8002CC04 of SELECT.EXE: once バトルスタート has its size, the seven balls turn
/// around the centre and close in on it, then burst towards the player until one of them covers the screen. The game moves them
/// once a picture; this gives their place, their scale and whether they show, counted in pictures.
/// </summary>
public sealed class VsDepartureMotion
{
    private const float FullScale = 0x1000;

    // The game draws one picture without the balls before them, and three between the two moves.
    private const int StillPictures = 1;
    private const int HiddenPictures = 3;

    private readonly VsSelectConstants _constants;
    private readonly ModeSelectConstants _table;
    private readonly int _burstRadius;

    /// <param name="table">The sine table, which the mode menu uses too.</param>
    /// <exception cref="InvalidDataException">The constants do not make the departure of the game.</exception>
    public VsDepartureMotion(VsSelectConstants constants, ModeSelectConstants table)
    {
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(table);
        _constants = constants;
        _table = table;
        BallCount = Get("orbit.ballCount");
        // The loop ends on the scale of the first ball, which starts late and grows as the others do.
        int growStep = Get("burst.growStep");
        if (BallCount != table.BallCount || Get("burst.ballCount") != BallCount || Get("burst.centreGrowStep") != growStep || growStep <= 0 || Get("orbit.radiusStep") >= 0)
            throw new InvalidDataException("SELECT.EXE: the balls of the departure are not the seven of the mode menu.");

        PlatePictures = Get("start.growCount") + 1;
        OrbitStart = PlatePictures + StillPictures;
        // The balls close in until their circle is this small; the burst starts from the circle where they stop.
        int radius = Get("orbit.startRadius");
        for (; radius >= Get("orbit.endRadius"); radius += Get("orbit.radiusStep"))
            OrbitPictures++;
        _burstRadius = radius;
        BurstStart = OrbitStart + OrbitPictures + HiddenPictures;
        CentreStart = Get("burst.centreStart") - 1;
        int grown = 0;
        for (int scale = (int)FullScale; scale < Get("burst.endScale"); scale += growStep)
            grown++;
        CentrePictures = grown;
        CentreEndScale = 1 + grown * growStep / FullScale;
        BurstPictures = CentreStart + grown;
        TotalPictures = BurstStart + BurstPictures;
    }

    public int BallCount { get; }

    /// <summary>The pictures in which the plate takes its size.</summary>
    public int PlatePictures { get; }

    public int OrbitStart { get; }
    public int OrbitPictures { get; }
    public int BurstStart { get; }
    public int BurstPictures { get; }

    /// <summary>When the ball of the centre starts to grow, from <see cref="BurstStart"/>. It shows one picture later.</summary>
    public int CentreStart { get; }
    public int CentrePictures { get; }
    public float CentreEndScale { get; }

    public int TotalPictures { get; }

    /// <summary>The place of a ball from the centre of the screen, and its scale, in a picture of the orbit.</summary>
    /// <param name="ball">From 0.</param>
    public (Vector2 Place, float Scale) Orbit(int ball, int picture) => (
        OnCircle(_constants.DepartureAngles[ball] + picture * Get("orbit.angleStep"), Get("orbit.startRadius") + picture * Get("orbit.radiusStep")),
        (Get("orbit.startScale") + (picture + 1) * Get("orbit.scaleStep")) / FullScale);

    /// <summary>When a ball leaves the centre, from <see cref="BurstStart"/>.</summary>
    /// <param name="ball">From 1: the first ball stays at the centre.</param>
    public int BurstDelay(int ball) => ball - 1 << Get("burst.delayShift");

    /// <summary>The place and the scale of a ball, a number of pictures after it left the centre.</summary>
    public (Vector2 Place, float Scale) Burst(int ball, int picture) => (
        OnCircle(ball == 1 ? 0 : Get($"burst.angle{ball}"), _burstRadius + picture * Get("burst.radiusStep")),
        1 + picture * Get("burst.growStep") / FullScale);

    private Vector2 OnCircle(int angle, int radius)
    {
        int turned = angle % _table.Get("orbit.angleCount");
        double scale = radius / _table.GetDouble("orbit.sineScale");
        return new Vector2((float)(-_table.Sine(turned) * scale), (float)(_table.Cosine(turned) * scale));
    }

    private int Get(string name) => _constants.Get(name);
}
