namespace Sholto.Interface.Bench.Scenario;

public sealed class BenchScenario
{
    public IReadOnlyList<ScenarioAction> Actions { get; init; } = [];
}
