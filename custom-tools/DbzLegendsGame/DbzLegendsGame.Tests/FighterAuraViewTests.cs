using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class FighterAuraViewTests
{
    private readonly Entity _moving, _trail, _upright;
    private readonly FighterAuraView _aura;

    public FighterAuraViewTests()
    {
        Guid[] materials = [Guid.NewGuid(), Guid.NewGuid()];
        var assets = new KiAttackAssets
        {
            Blast = Guid.NewGuid(),
            ChargeFlameStart = Guid.NewGuid(),
            ChargeFlame = Guid.NewGuid(),
            HandGlow = Guid.NewGuid(),
            AuraMotionModel = Guid.NewGuid(),
            AuraTrailModel = Guid.NewGuid(),
            AuraUprightModel = Guid.NewGuid(),
            AuraMaterials = materials,
            Effects = null!,
        };
        _aura = new FighterAuraView(new World(), assets, KiAttackValues.Settings.Aura, KiAttackValues.First with { AuraColor = 1 }, new Random(1));
        Entity[] entities = [.. _aura.Entities];
        (_moving, _trail, _upright) = (entities[0], entities[1], entities[2]);
        Assert.All(entities, entity => Assert.Equal(materials[1],
            Assert.Single(((StaticModelComponent)entity.RootComponent).MaterialOverrides).MaterialAssetId));
    }

    private void Play(bool isLit, Vector3 movement, float seconds, Vector3 ground = default)
    {
        for (int i = (int)MathF.Round(seconds * 60); i > 0; i--)
            _aura.Update(isLit, movement, 1 / 60f);
        _aura.Place(ground);
    }

    [Fact]
    public void It_stands_around_a_fighter_that_stays()
    {
        Play(true, Vector3.Zero, 1, new Vector3(10, 5, 20));

        Assert.True(_upright.IsVisible);
        Assert.False(_moving.IsVisible);
        Assert.False(_trail.IsVisible);
        Assert.Equal(new Vector3(10, 5 + KiAttackValues.First.UprightAura.Height, 20), _upright.RootComponent.LocalPosition);
        Assert.Equal(KiAttackValues.First.UprightAura.Length, _upright.RootComponent.LocalScale.Y, 0.001);
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(0, 0, 1)]
    [InlineData(-1, 1, 1)]
    [InlineData(0, 1, 0)]
    [InlineData(0, -1, 0)]
    public void It_goes_along_the_movement_with_a_trail(float x, float y, float z)
    {
        var movement = Vector3.Normalize(new Vector3(x, y, z));
        Play(true, movement, 1);

        Assert.True(_moving.IsVisible);
        Assert.True(_trail.IsVisible);
        Assert.False(_upright.IsVisible);
        Vector3 forward = Vector3.Transform(Vector3.Forward, _moving.RootComponent.LocalOrientation);
        Assert.True(Vector3.Distance(movement, forward) < 0.001f, forward.ToString());
    }

    [Fact]
    public void It_keeps_its_heading_while_it_fades_then_disappears()
    {
        Play(true, Vector3.UnitX, 1);
        Play(false, Vector3.UnitZ, 0.2f);
        Assert.True(_moving.IsVisible);
        Assert.False(_trail.IsVisible);
        Vector3 forward = Vector3.Transform(Vector3.Forward, _moving.RootComponent.LocalOrientation);
        Assert.True(Vector3.Distance(Vector3.UnitX, forward) < 0.001f, forward.ToString());

        Play(false, Vector3.Zero, 1);
        Assert.All(_aura.Entities, entity => Assert.False(entity.IsVisible));
    }

    [Fact]
    public void It_can_be_hidden_at_once()
    {
        Play(true, Vector3.UnitX, 1);
        _aura.Stop();
        Assert.All(_aura.Entities, entity => Assert.False(entity.IsVisible));
    }
}
