using Xunit;

// The engine's writers work on process-wide state (EngineEnvironment.ProjectPath, the asset catalog).
[assembly: CollectionBehavior(DisableTestParallelization = true)]
