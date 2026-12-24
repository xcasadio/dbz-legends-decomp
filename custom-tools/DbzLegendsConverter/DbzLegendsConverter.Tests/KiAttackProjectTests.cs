using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class KiAttackProjectTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    private const double Rate = 19.942;

    private T Read<T>(string path) where T : class
    {
        var content = new AssetContentManager();
        BattleData.Register(content.TypedDataSchemas);
        CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath = project.Output;
        AssetCatalog.Load(Path.Combine(project.Output, "AssetInfos.json"));
        AssetLoaderRegistry.RegisterLoaders(content);
        return content.LoadCopy<TypedDataAsset>(project.Files.Single(file => file.Value == path).Key).ReadData<T>();
    }

    [Fact]
    public void The_38_fighters_are_read_back_as_written()
    {
        FighterKiAttackTable written = KiAttackDataWriter.Fighters(project.KiAttacks);
        FighterKiAttackTable table = Read<FighterKiAttackTable>(KiAttackDataWriter.FightersPath);

        Assert.Equal(Enumerable.Range(1, 38), table.Fighters.Select(fighter => fighter.Number));
        Assert.Equal(written.Fighters, table.Fighters);
        Assert.Throws<KeyNotFoundException>(() => table.Of(39));
    }

    // Forward and height, from the side views of the archives; those of 1 and 4 were also measured in the emulator (task 1.2).
    [Theory]
    [InlineData(1, 30, 45, 22, 26, 20, 61)]
    [InlineData(4, 21, 30, 14, 15, 15, 39)]
    [InlineData(21, 49, 49, 32, 32, 39, 70)]
    [InlineData(34, 28, 31, 15, 19, 25, 55)]
    public void A_blast_leaves_from_the_hand(int number, int forward, int height, int lowForward, int lowHeight, int highForward, int highHeight)
    {
        FighterKiAttackStats fighter = Read<FighterKiAttackTable>(KiAttackDataWriter.FightersPath).Of(number);

        Assert.Equal(new HandPlace(forward, height), fighter.LevelHand);
        Assert.Equal(new HandPlace(lowForward, lowHeight), fighter.LowHand);
        Assert.Equal(new HandPlace(highForward, highHeight), fighter.HighHand);
    }

    [Fact]
    public void The_common_values_are_written_in_seconds()
    {
        KiAttackSettings settings = Read<KiAttackSettings>(KiAttackDataWriter.SettingsPath);

        Assert.Equal(638.1, settings.BlastSpeed, 0.5);
        Assert.Equal((2.006, 2.006, Rate), (settings.ChargeSeconds, settings.BlastSeconds, settings.ShotsPerSecond), Close);
        Assert.Equal((135f, 22.5f, 45f), (settings.MaximumDeflectionDegrees, settings.LowAimDegrees, settings.HighAimDegrees));
        Assert.Equal([(0f, 0f), (10f, 10f), (20f, 10f)], settings.Spreads.Select(spread => (spread.Horizontal, spread.Vertical)));
        Assert.Equal((0.0, 0.5015, 1.0029), (settings.Spreads[0].FromSeconds, settings.Spreads[1].FromSeconds, settings.Spreads[2].FromSeconds), Close);
    }

    [Fact]
    public void The_effects_have_the_values_of_the_game()
    {
        BattleEffectSettings effects = Read<KiAttackSettings>(KiAttackDataWriter.SettingsPath).Effects;

        Assert.Equal(1.125f, effects.UnitsPerPixel);
        Assert.Equal(new EffectPlace(5, 25, 35), effects.HitPlace);
        Assert.Equal(new EffectPlace(20, 0, 70), effects.ChargeSparkPlace);
        Assert.Equal(5, effects.MaximumAfterimages);
        Assert.Equal((2 / Rate, 1 / Rate, 5 / Rate), (effects.ChargeSparkSeconds, effects.AfterimageSpacingSeconds, effects.AfterimageSeconds), Close);
        Assert.True(effects.DepthOffset > FlightTrialWriter.DepthOffset(project.Fighters, FlightTrialWriter.MeleeName, project.Constants));
    }

    [Fact]
    public void Every_asset_of_the_ki_attacks_is_in_the_catalog()
    {
        KiAttackAssets assets = Read<KiAttackAssets>(KiAttackDataWriter.AssetsPath);
        Assert.EndsWith("ki-blast.directionalAnim2d", project.Files[assets.Blast]);
        Assert.All([assets.ChargeFlameStart, assets.ChargeFlame, assets.HandGlow], id => Assert.EndsWith(".anim2d", project.Files[id]));
        Assert.All([assets.AuraMotionModel, assets.AuraTrailModel, assets.AuraUprightModel], id => Assert.EndsWith(".staticModel", project.Files[id]));
        Assert.Equal(10, assets.AuraMaterials.Distinct().Count());
        Assert.All(assets.AuraMaterials, id => Assert.EndsWith(".material", project.Files[id]));
        Assert.Equal(17, assets.Effects.All().Distinct().Count());
        Assert.All(assets.Effects.All(), id => Assert.EndsWith(".vfx", project.Files[id]));
    }

    [Fact]
    public void The_trial_world_starts_its_script()
    {
        Assert.Equal(typeof(KiAttackTrialScript).FullName, (string?)project.Json(KiAttackTrialWriter.WorldPath)["script_class_name"]);
        Assert.Equal(KiAttackTrialWriter.WorldPath, (string?)project.Json(KiAttackTrialWriter.Name + ".json")["FirstWorldLoaded"]);
    }

    [Fact]
    public void The_aura_has_the_values_of_the_game_at_each_step()
    {
        AuraSettings aura = Read<KiAttackSettings>(KiAttackDataWriter.SettingsPath).Aura;

        Assert.Equal(280.4, aura.TurnDegreesPerSecond, 0.5);
        Assert.Equal((0.75f, 1.5f), (aura.Brightness, aura.TrailBrightness));
        Assert.Equal((0.150, 0.501), (aura.MotionAppearSeconds, aura.FadeSeconds), (one, other) => Math.Abs(one.Item1 - other.Item1) < 0.001 && Math.Abs(one.Item2 - other.Item2) < 0.001);
        for (int step = 0; step < 3; step++)
        {
            float time = (float)(step / Rate);
            Assert.Equal(500 * (step + 1) / 4096.0, aura.MotionAppearScale.At(time), 0.001);
            Assert.Equal((0x60 + 0x20 * step) / 128.0, aura.MotionAppearBrightness.At(time), 0.001);
            Assert.Equal((0x70 - 0x10 * step) / 128.0, aura.FadeBrightness.At(time), 0.001);
        }
    }

    private static bool Close((double, double, double) one, (double, double, double) other)
        => Math.Abs(one.Item1 - other.Item1) < 0.002 && Math.Abs(one.Item2 - other.Item2) < 0.002 && Math.Abs(one.Item3 - other.Item3) < 0.01;
}
