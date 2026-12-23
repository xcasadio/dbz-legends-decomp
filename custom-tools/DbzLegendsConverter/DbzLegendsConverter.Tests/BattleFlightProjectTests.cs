using CasaEngine.Core.Logging;
using CasaEngine.EditorServices.Scripting;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Data;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Configuration.Project;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class BattleFlightProjectTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    private T Read<T>(string path) where T : class
    {
        var schemas = new AssetContentManager();
        BattleData.Register(schemas.TypedDataSchemas);
        CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath = project.Output;
        AssetCatalog.Load(Path.Combine(project.Output, "AssetInfos.json"));
        AssetLoaderRegistry.RegisterLoaders(schemas);
        return schemas.LoadCopy<TypedDataAsset>(project.Files.Single(file => file.Value == path).Key).ReadData<T>();
    }

    [Fact]
    public void The_fighters_are_written_per_second()
    {
        FighterFlightTable table = Read<FighterFlightTable>(BattleFlightDataWriter.FightersPath);

        Assert.Equal(Enumerable.Range(1, 38), table.Fighters.Select(fighter => fighter.Number));
        FighterFlightStats first = table.Of(1), slowest = table.Of(25);
        Assert.InRange(first.ForwardSpeed, 737.9 * 0.998, 737.9 * 1.002);
        Assert.InRange(first.BackSpeed, 698.0 * 0.998, 698.0 * 1.002);
        Assert.InRange(first.AuraKiPerSecond, 838 * 0.998, 838 * 1.002);
        Assert.Equal((618.2, 598.3, 1276.3),
            (Math.Round(slowest.ForwardSpeed, 1), Math.Round(slowest.BackSpeed, 1), Math.Round(slowest.AuraKiPerSecond, 1)));
        Assert.Throws<KeyNotFoundException>(() => table.Of(39));
        // The numbers 1 and 4 of the game, from the names of their archives.
        Assert.All(table.Fighters, fighter => Assert.Contains(fighter.Code, project.Fighters.Select(source => source.Code)));
        Assert.Same(table.Fighters.First(fighter => fighter.Code == "gkn"), table.Of("gkn"));
    }

    [Fact]
    public void The_common_values_are_written_in_seconds()
    {
        BattleFlightSettings settings = Read<BattleFlightSettings>(BattleFlightDataWriter.SettingsPath);

        Assert.Equal(0.201, settings.AccelerationSeconds, 3);
        Assert.Equal(1.5f, settings.AuraSpeedFactor);
        Assert.Equal(25f, settings.ApproachDistance);
        Assert.Equal(997.1, settings.DashSpeed, 1);
        Assert.Equal(0.752, settings.DashSeconds, 3);
        Assert.Equal(20f, settings.SideDashDegrees);
        Assert.Equal(45f, settings.BackDashDegrees);
        Assert.Equal((16000f, 16000f), (settings.StartKi, settings.MaximumKi));
        Assert.Equal(5982.6, settings.ChargeKiPerSecond, 1);
        Assert.Equal((400f, 400f), (settings.ExhaustionKi, settings.RecoveredKi));
        Assert.Equal(3.009, settings.ExhaustionSeconds, 3);
    }

    [Fact]
    public void The_values_of_the_arenas_are_written()
    {
        BattleStageSettings stage = Read<BattleStageSettings>(BattleFlightDataWriter.StagePath);
        Assert.Equal((8f, 4f, 1600f), (stage.BackdropPairsPerTurn, stage.EntranceSeconds, stage.StartHealth));
        Assert.Equal(2385.3, stage.BackdropDistance, 0.05);
    }

    // The editor's way: a copy of the assembly in a context that can be unloaded.
    [Fact]
    public void The_project_loads_with_its_gameplay_assembly()
    {
        Func<string, System.Reflection.Assembly> loader = GameSettings.AssemblyManager.AssemblyLoader;
        string previousDll = GameSettings.ProjectSettings.GameplayDllName;
        var log = new Problems();
        Logs.AddLogger(log);
        try
        {
            GameSettings.AssemblyManager.AssemblyLoader = EditorScriptAssemblyService.LoadShadowCopy;
            ProjectSettingsHelper.Load(Path.Combine(project.Output, ProjectWriter.ProjectFileName));

            Assert.Equal("DbzLegendsGame.dll", GameSettings.ProjectSettings.GameplayDllName);
            Assert.Equal("DbzLegendsGame", EditorScriptAssemblyService.LoadedAssembly?.GetName().Name);
            Assert.Equal(ProjectWriter.WorldRelativePath, GameSettings.ProjectSettings.FirstWorldLoaded);
            Assert.Empty(log.Messages);
        }
        finally
        {
            log.Close();
            EditorScriptAssemblyService.Unload();
            GameSettings.AssemblyManager.AssemblyLoader = loader;
            GameSettings.ProjectSettings.GameplayDllName = previousDll;
        }
    }

    /// <summary>The warnings and errors, until it is closed: the engine keeps its loggers.</summary>
    private sealed class Problems : ILogger
    {
        private bool _closed;

        public List<string> Messages { get; } = [];

        public void Close() => _closed = true;
        public void WriteTrace(string msg) { }
        public void WriteDebug(string msg) { }
        public void WriteInfo(string msg) { }
        public void WriteWarning(string msg) => WriteError(msg);

        public void WriteError(string msg)
        {
            if (!_closed)
                Messages.Add(msg);
        }
    }
}
