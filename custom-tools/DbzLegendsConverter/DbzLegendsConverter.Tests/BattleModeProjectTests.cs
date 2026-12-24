using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>What the mode of the battle finds in a converted project.</summary>
public sealed class BattleModeProjectTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    private AssetContentManager OpenAssets()
    {
        var assets = new AssetContentManager();
        EngineEnvironment.ProjectPath = project.Output;
        AssetCatalog.Load(Path.Combine(project.Output, "AssetInfos.json"));
        AssetLoaderRegistry.RegisterLoaders(assets);
        return assets;
    }

    [Fact]
    public void Every_document_of_a_battle_is_there()
    {
        AssetContentManager assets = OpenAssets();

        BattleDocuments documents = BattleDocuments.Load(assets);

        BattleConfiguration battle = BattleData.Load<BattleConfiguration>(assets, BattleData.DefaultConfigurationName);
        Assert.All(battle.Team1.Fighters.Concat(battle.Team2.Fighters), character => Assert.NotNull(documents.FighterMelees.Of(character)));
        Assert.Equal((3, 3), (documents.Rules.Team1Places.Count, documents.Rules.Team2Places.Count));
    }

    [Fact]
    public void Each_fighter_and_the_shadow_have_an_entity_to_bring_in()
    {
        FighterFlightTable table = BattleDocuments.Load(OpenAssets()).FighterFlights;
        Assert.Equal(BattleConfiguration.CharacterCount, table.Fighters.Count);

        foreach (FighterFlightStats fighter in table.Fighters)
        {
            Entity entity = Entity(BattleGameplayMode.FighterAsset(fighter.Code));
            AnimatedSpriteComponent sprite = Assert.Single(entity.RootComponent.Children.OfType<AnimatedSpriteComponent>());
            string[] animations = [.. sprite.DirectionalAnimationAssetIds.Select(id => Path.GetFileNameWithoutExtension(project.Files[id]))];
            Assert.All(FighterMeleeAnimations.Definitions, blow => Assert.Contains($"{fighter.Code}-{blow.Name}", animations));
            Assert.NotNull(entity.GetComponent<CharacterControllerComponent>());
        }

        Assert.NotNull(Entity(BattleGameplayMode.ShadowAsset).RootComponent);
    }

    [Fact]
    public void The_trial_project_opens_the_default_battle()
    {
        JObject trial = project.Json(ProjectWriter.BattleTrialName + ".json");

        Assert.Equal(BattleArenas.WorldPath(BattleRulesDataWriter.DefaultBattle.Arena), (string?)trial["FirstWorldLoaded"]);
    }

    private Entity Entity(string name)
    {
        AssetInfo info = AssetCatalog.Get(name) ?? throw new InvalidOperationException($"The project has no '{name}'.");
        var entity = new Entity();
        entity.Load(project.Json(info.FileName));
        return entity;
    }
}
