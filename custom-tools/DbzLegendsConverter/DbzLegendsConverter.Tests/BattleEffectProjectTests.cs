using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Effects;
using CasaEngine.Framework.Particles.Authoring;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class BattleEffectProjectTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    private const double Rate = 19.942;

    private VisualEffectAsset Effect(string name)
    {
        var effect = new VisualEffectAsset();
        effect.Load(project.Json(BattleEffectWriter.PathOf(name, ".vfx")));
        return effect;
    }

    private ParticleEffectAsset Particles(string name)
    {
        var particles = new ParticleEffectAsset();
        particles.Load(project.Json(project.Files[((VisualEffectParticlesElement)Assert.Single(Effect(name).Elements)).ParticleAssetId]));
        return particles;
    }

    private Animation2dData Animation(string name)
    {
        var animation = new Animation2dData();
        animation.Load(project.Json(BattleEffectWriter.PathOf(name, ".anim2d")));
        return animation;
    }

    [Fact]
    public void Each_short_effect_is_valid_and_shows_one_picture_until_its_end()
    {
        Assert.Equal(17, BattleEffectWriter.ShortEffects.Count);
        foreach ((string name, string source, bool isMirrored) in BattleEffectWriter.ShortEffects)
        {
            VisualEffectAsset effect = Effect(name);
            ParticleEffectAsset particles = Particles(name);
            int steps = BattleEffect.Definitions.Single(definition => definition.Name == source).Pictures.Length;

            Assert.Empty(effect.LoadErrors);
            Assert.Empty(effect.Validate().Errors);
            Assert.Empty(particles.Validate());
            Assert.Equal(steps / Rate, effect.DurationSeconds, 0.002);

            ParticleEmitterDefinition emitter = Assert.Single(particles.Emitters);
            Assert.False(emitter.Looping);
            Assert.Equal((1, 0f), (emitter.MaxParticles, emitter.Emission.RateOverTime));
            Assert.Equal(steps, emitter.Renderer.Flipbook.FrameCount);
            Assert.Equal(steps / Rate, emitter.Initial.Lifetime.Max, 0.002);
            Assert.Equal(isMirrored ? 1 : 0, emitter.Flip.XProbability);
            Assert.EndsWith(BattleEffectWriter.PathOf(BattleEffectWriter.SheetName(source), ".texture"), project.Files[emitter.Renderer.TextureAssetId]);
        }
    }

    [Fact]
    public void The_catalog_finds_each_asset_of_the_effects_by_its_name()
    {
        ILookup<string, string> files = project.Json("AssetInfos.json")["asset_infos"]!
            .ToLookup(info => (string)info["name"]!, info => (string)info["file_name"]!);
        string[] shared = files.Where(name => name.Count() > 1 && name.Any(file => file.StartsWith(BattleEffectWriter.Directory + Path.DirectorySeparatorChar)))
            .Select(name => $"{name.Key}: {string.Join(", ", name)}").ToArray();

        Assert.Empty(shared);
    }

    [Fact]
    public void An_effect_has_the_size_of_the_game()
        // 58 x 50 pixels at 1.125 unit per pixel.
        => Assert.Equal(new Microsoft.Xna.Framework.Vector2(65.25f, 56.25f), Particles("blast-impact").Emitters[0].Initial.Size.Max);

    [Fact]
    public void The_blast_is_long_from_the_side_and_lasts_its_flight()
    {
        var set = new DirectionalAnimation2dData();
        set.Load(project.Json(BattleEffectWriter.PathOf(BattleEffectWriter.Blast, ".directionalAnim2d")));
        var errors = new List<string>();
        set.CollectErrors(project.Files.ContainsKey, errors);

        Assert.Empty(errors);
        Assert.Equal(Enumerable.Range(0, 8).Select(i => i * 45f), set.Directions.Select(direction => direction.AngleDegrees));
        Assert.Equal(
            ["front", "front", "side flipped", "front", "front", "front", "side", "front"],
            set.Directions.Select(direction => (project.Files[direction.AnimationId].Contains(BattleEffect.BlastSide) ? "side" : "front")
                + (direction.FlipX ? " flipped" : "")));
        foreach (string name in new[] { BattleEffect.BlastFront, BattleEffect.BlastSide })
        {
            Animation2dData animation = Animation(name);
            Assert.Equal(AnimationType.Once, animation.AnimationType);
            Assert.Equal(2.006, animation.Tracks[0].SpriteKeyframes[^1].TimeSeconds, 0.002);
        }
    }

    [Theory]
    [InlineData("charge-flame-start", AnimationType.Once, 1, 2, 3, 4, 5)]
    [InlineData("charge-flame", AnimationType.Loop, 6, 7, 8, 8)]
    [InlineData("hand-glow", AnimationType.Loop, 1, 2, 0)]
    public void A_held_effect_shows_the_pictures_of_the_game(string name, AnimationType type, params int[] pictures)
    {
        Animation2dData animation = Animation(name);
        List<Animation2dGuidKeyframeData> keys = animation.Tracks[0].SpriteKeyframes;

        Assert.Equal(type, animation.AnimationType);
        Assert.Equal(pictures.Append(pictures[^1]), keys.Select(key => int.Parse(Path.GetFileNameWithoutExtension(project.Files[key.Value]).Split("image")[^1])));
        Assert.All(keys.Select((key, i) => (key.TimeSeconds, i)), key => Assert.Equal(key.i / Rate, key.TimeSeconds, 0.002));
        foreach (Animation2dGuidKeyframeData key in keys)
        {
            var sprite = new SpriteData();
            sprite.Load(project.Json(project.Files[key.Value]));
            Assert.Equal((sprite.PositionInTexture.Width / 2, sprite.PositionInTexture.Height / 2), (sprite.Origin.X, sprite.Origin.Y));
        }
    }
}
