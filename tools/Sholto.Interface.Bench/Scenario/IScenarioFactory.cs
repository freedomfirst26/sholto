namespace Sholto.Interface.Bench.Scenario;

/// <summary>Creates a validated <see cref="BenchScenario"/> from scenario JSON.</summary>
public interface IScenarioFactory
{
    BenchScenario Create(string json);

    BenchScenario CreateFromFile(string path);
}
