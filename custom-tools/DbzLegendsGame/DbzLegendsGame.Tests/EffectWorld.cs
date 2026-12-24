using System.Reflection;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Effects;
using CasaEngine.Framework.Particles.Authoring;
using CasaEngine.Framework.Scene.Entities;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Tests;

/// <summary>A world without a window, with small effects made here. The name of an effect starts the name of its entity.</summary>
internal sealed class EffectWorld : IDisposable
{
    public const float EffectSeconds = 0.3f;

    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    private readonly AssetContentManager _content;
    private readonly Dictionary<Guid, AssetInfo> _infos = [];
    private readonly Dictionary<string, object> _files = [];
    private readonly Dictionary<Guid, string> _names = [];

    public EffectWorld()
    {
        CasaEngineGame game = Headless.World.Game;
        _content = new AssetContentManager { RuntimeContext = new EngineRuntimeContext(null, Path.GetTempPath(), id => _infos.GetValueOrDefault(id)) };
        typeof(Game).GetField("_components", Hidden)!.SetValue(game, new GameComponentCollection());
        typeof(CasaEngineGame).GetField($"<{nameof(CasaEngineGame.AssetContentManager)}>k__BackingField", Hidden)!.SetValue(game, _content);
        var loader = new FileLoader(_files);
        _content.RegisterAssetLoader(typeof(VisualEffectAsset), loader);
        _content.RegisterAssetLoader(typeof(ParticleEffectAsset), loader);

        Assets = new BattleEffectAssets
        {
            Hit = Effect("hit"),
            GuardedHit = Effect("guarded"),
            ComboHit = Effect("combo"),
            HeavyHitRight = Effect("heavy-right"),
            HeavyHitLeft = Effect("heavy-left"),
            BlastImpact = Effect("impact"),
            AttackSmoke = Effect("attack-smoke"),
            LaunchSmoke = Effect("launch-smoke"),
            Dust = Effect("dust"),
            SideDustRight = Effect("dust-right"),
            SideDustLeft = Effect("dust-left"),
            SpeedLines = Effect("speed-lines"),
            ChargeSparks = [Effect("spark-0"), Effect("spark-1"), Effect("spark-2"), Effect("spark-3"), Effect("spark-4")],
        };
    }

    public HeadlessWorld Headless { get; } = new();

    public AssetContentManager Content => _content;

    public BattleEffectAssets Assets { get; }

    /// <summary>What the ki of some fighters needs, without a picture: Guid.Empty has nothing to load.</summary>
    public BattleKiDocuments KiDocuments(IEnumerable<int> characters) => new(
        new KiAttackAssets
        {
            Blast = Guid.Empty, ChargeFlameStart = Guid.Empty, ChargeFlame = Guid.Empty, HandGlow = Guid.Empty,
            AuraMotionModel = Guid.Empty, AuraTrailModel = Guid.Empty, AuraUprightModel = Guid.Empty, AuraMaterials = [Guid.Empty],
            Effects = Assets,
        },
        KiAttackValues.Settings,
        new FighterKiAttackTable { Fighters = [.. characters.Select(number => KiAttackValues.First with { Number = number })] });

    /// <summary>The effects that play, by name.</summary>
    public List<string> Playing() => [.. Headless.World.Entities.Where(entity => !entity.ToBeRemoved).Select(NameOf).OfType<string>()];

    /// <summary>The name of the effect an entity shows, or null.</summary>
    // The longest name first: "dust" also starts "dust-right".
    public string? NameOf(Entity entity) => _names.Values.OrderByDescending(name => name.Length).FirstOrDefault(name => entity.Name.Contains(name));

    public void Dispose() => Headless.Dispose();

    private Guid Add(object asset, string name)
    {
        Guid id = Guid.NewGuid();
        _infos.Add(id, new AssetInfo(id) { Name = name, FileName = name });
        _files.Add(name, asset);
        return id;
    }

    private Guid Effect(string name)
    {
        var particles = new ParticleEffectAsset();
        particles.Emitters.Add(new ParticleEmitterDefinition
        {
            Name = name,
            Duration = EffectSeconds,
            Looping = false,
            MaxParticles = 1,
            Emission = { RateOverTime = 0, Bursts = { new ParticleBurst { CountMin = 1, CountMax = 1 } } },
        });
        var effect = new VisualEffectAsset
        {
            Name = name,
            DurationSeconds = EffectSeconds,
            Elements = { new VisualEffectParticlesElement { ParticleAssetId = Add(particles, name + ".particle") } },
        };
        Guid id = Add(effect, name + ".vfx");
        _names.Add(id, name);
        return id;
    }

    private sealed class FileLoader(Dictionary<string, object> files) : IAssetLoader
    {
        public object LoadAsset(string fileName, AssetContentManager assetContentManager) => files[Path.GetFileName(fileName)];

        public bool IsFileSupported(string fileName) => true;
    }
}
