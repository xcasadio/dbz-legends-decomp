using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class HeldEffectTests
{
    [Fact]
    public void A_held_effect_follows_its_place_until_it_ends()
    {
        var effect = new HeldEffect(new World(), "glow", SpriteBlendMode.Additive, new Vector2(1, 2), 30, Guid.NewGuid());
        Assert.False(effect.Entity.IsVisible);

        effect.Show(new Vector3(1, 2, 3));
        effect.Show(new Vector3(4, 5, 6));
        Assert.True(effect.Entity.IsVisible);
        Assert.Equal(new Vector3(4, 5, 6), effect.Entity.RootComponent.LocalPosition);

        effect.Show(null);
        Assert.False(effect.Entity.IsVisible);
        Assert.False(effect.Entity.IsEnabled);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void A_fighter_leaves_one_image_per_step_and_each_one_fades(int rate)
    {
        BattleEffectSettings settings = KiAttackValues.Settings.Effects;
        var fighter = new AnimatedSpriteComponent { DepthOffset = 12, LocalScale = new Vector3(1.125f) };
        _ = new Entity { RootComponent = fighter };
        var images = new FighterAfterimages(new World(), fighter, settings);
        int Visible() => images.Entities.Count(entity => entity.IsVisible);
        void Play(bool isLeaving, float seconds)
        {
            for (int i = (int)MathF.Round(seconds * rate); i > 0; i--)
            {
                fighter.LocalPosition += new Vector3(600f / rate, 0, 0);
                images.Update(isLeaving, 1f / rate);
            }
        }

        // Four steps of the game are 0.2006 s.
        Play(true, 0.2f);
        Assert.Equal(4, Visible());
        Assert.Equal(4, images.Entities.Where(entity => entity.IsVisible).Select(entity => entity.RootComponent.LocalPosition.X).Distinct().Count());
        AnimatedSpriteComponent first = (AnimatedSpriteComponent)images.Entities.First().RootComponent;
        Assert.Equal((SpriteBlendMode.Additive, 12f, new Vector3(1.125f)), (first.BlendMode, first.DepthOffset, first.LocalScale));
        Assert.InRange(first.Color.R, 40, 90);

        Play(false, 0.1f);
        Assert.InRange(Visible(), 1, 3);
        Play(false, 0.2f);
        Assert.Equal(0, Visible());
    }

    [Fact]
    public void The_images_can_be_hidden_at_once_and_are_never_more_than_five()
    {
        BattleEffectSettings settings = KiAttackValues.Settings.Effects;
        var fighter = new AnimatedSpriteComponent();
        _ = new Entity { RootComponent = fighter };
        var images = new FighterAfterimages(new World(), fighter, settings);
        for (int i = 0; i < 100; i++)
        {
            images.Update(true, 1 / 60f);
            Assert.InRange(images.Entities.Count(entity => entity.IsVisible), 1, 5);
        }

        images.Stop();
        Assert.All(images.Entities, entity => Assert.False(entity.IsVisible));
    }
}
