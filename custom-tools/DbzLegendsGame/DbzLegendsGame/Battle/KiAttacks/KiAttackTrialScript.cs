using System.Diagnostics;
using CasaEngine.Core.Logging;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// Shows the parts of the ki attacks without a fight: the ten colours of the aura, one after the other in
/// its two forms, every short effect in turn,
/// and as many blasts as six fighters can have in flight. It logs the time the blasts take.
/// </summary>
public sealed class KiAttackTrialScript : ArenaScript
{
    private const int Blasts = 180;
    private const float ColumnWidth = 45, AuraSide = 130, EffectHeight = 40, EffectSeconds = 0.25f, ColorSeconds = 3, LogSeconds = 2;

    // The blasts find no fighter here: their searches still go through the physics of the world.
    private sealed class NoHits : IHitResolver
    {
        public KiBlastResponse RespondToKiBlast(int shooter, int target) => KiBlastResponse.PassThrough;

        public HitResult Resolve(in HitRequest hit) => default;
    }

    private readonly List<(FighterAuraView View, Vector3 Place, bool IsMoving)> _auras = [];
    private readonly Stopwatch _watch = new();
    private readonly Random _random = new(1);
    private KiAttackSettings _settings = null!;
    private BattleEffects _effects = null!;
    private Action<Vector3>[] _plays = [];
    private KiBlastPhysicsContacts _contacts = null!;
    private KiBlastField _field = null!;
    private float _time, _nextEffect, _nextBlasts, _nextLog;
    private int _effect, _updates;

    public override void OnBeginPlay(World world)
    {
        base.OnBeginPlay(world);
        AssetContentManager content = world.Game.AssetContentManager;
        var assets = BattleData.Load<KiAttackAssets>(content, BattleData.KiAttackAssetsName);
        _settings = BattleData.Load<KiAttackSettings>(content, BattleData.KiAttackSettingsName);
        FighterKiAttackStats first = BattleData.Load<FighterKiAttackTable>(content, BattleData.FighterKiAttacksName).Of(1);
        int colors = assets.AuraMaterials.Count;
        for (int color = 0; color < colors; color++)
        {
            FighterKiAttackStats stats = first with { AuraColor = color };
            _auras.Add((new FighterAuraView(world, assets, _settings.Aura, stats, _random), new Vector3(-AuraSide, 0, 0), false));
            _auras.Add((new FighterAuraView(world, assets, _settings.Aura, stats, _random), new Vector3(AuraSide, 0, 0), true));
        }

        _effects = new BattleEffects(world, assets.Effects, _settings.Effects, _random);
        Vector3 right = Vector3.UnitX;
        _plays =
        [
            place => _effects.LightHit(place, isGuarded: false), place => _effects.LightHit(place, isGuarded: true), _effects.ComboHit,
            place => _effects.HeavyHit(place, place + right, right), place => _effects.HeavyHit(place, place - right, right),
            _effects.BlastImpact, _effects.AttackSmoke, _effects.LaunchSmoke, _effects.SpeedLines,
            place => _effects.Dust(place, Vector3.UnitZ, right), place => _effects.Dust(place, right, right), place => _effects.Dust(place, -right, right),
            .. Enumerable.Range(0, assets.Effects.ChargeSparks.Count).Select(number => (Action<Vector3>)(place => _effects.ChargeSpark(number, place))),
        ];
        _contacts = new KiBlastPhysicsContacts(world.PhysicsWorld, _settings.BlastRadius, _ => null);
        _field = new KiBlastField(world, assets.Blast, _settings, _contacts, new NoHits(), _random, Blasts);
    }

    public override void Update(float elapsedTime)
    {
        base.Update(elapsedTime);
        // Two views per colour; an aura has a second to fade before the next one.
        int color = (int)(_time / ColorSeconds) % (_auras.Count / 2);
        bool isLit = _time % ColorSeconds < ColorSeconds - 1;
        for (int i = 0; i < _auras.Count; i++)
        {
            (FighterAuraView view, Vector3 place, bool isMoving) = _auras[i];
            view.Update(isLit && i / 2 == color, isMoving ? Vector3.UnitX : Vector3.Zero, elapsedTime);
            view.Place(place);
        }

        if (_time >= _nextEffect)
        {
            _nextEffect = _time + EffectSeconds;
            _plays[_effect](new Vector3((_effect - (_plays.Length - 1) / 2f) * ColumnWidth, EffectHeight, 0));
            _effect = (_effect + 1) % _plays.Length;
        }

        _watch.Start();
        _field.Update(elapsedTime, _time);
        _watch.Stop();
        _updates++;
        _time += elapsedTime;
        if (_time >= _nextBlasts)
        {
            _nextBlasts = _time + _settings.BlastSeconds + elapsedTime;
            for (int i = 0; i < Blasts; i++)
            {
                (float sine, float cosine) = MathF.SinCos(MathHelper.TwoPi * i / Blasts);
                _field.Launch(i % 6, 1, new KiBlastAim(new Vector3(0, EffectHeight, 0), new Vector3(cosine, 0, sine)), 0, _time);
            }
        }

        if (_time >= _nextLog)
        {
            Logs.WriteInfo($"Ki blasts: {_field.FlyingCount} in flight, {_watch.Elapsed.TotalMilliseconds / _updates:F3} ms per update.");
            _nextLog = _time + LogSeconds;
            _updates = 0;
            _watch.Reset();
        }
    }

    public override void OnEndPlay(World world)
    {
        _field.Remove();
        foreach ((FighterAuraView view, _, _) in _auras)
            view.Remove();
        _effects.Dispose();
        _contacts.Dispose();
        base.OnEndPlay(world);
    }
}
