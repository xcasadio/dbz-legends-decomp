using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Tests;

/// <summary>Answers a blast as told, and keeps the blows.</summary>
internal sealed class FixedHits(Func<int, KiBlastResponse> response) : IHitResolver
{
    public List<HitRequest> Hits { get; } = [];

    public KiBlastResponse RespondToKiBlast(int shooter, int target) => response(target);

    public HitResult Resolve(in HitRequest hit)
    {
        Hits.Add(hit);
        return new HitResult(HitOutcome.Landed);
    }
}

/// <summary>Upright planes across x: the fighters and the stage, without physics.</summary>
internal sealed class PlaneContacts(params (int? Fighter, float X)[] planes) : IKiBlastContacts
{
    public KiBlastContact? Find(Vector3 from, Vector3 to, SeatSet ignored)
    {
        KiBlastContact? first = null;
        foreach ((int? fighter, float x) in planes)
        {
            float fraction = (x - from.X) / (to.X - from.X);
            if (fraction is >= 0 and <= 1 && (fighter is not { } seat || !ignored.Contains(seat)) && (first is null || fraction < first.Value.Fraction))
                first = new KiBlastContact(fighter, fraction);
        }

        return first;
    }
}
