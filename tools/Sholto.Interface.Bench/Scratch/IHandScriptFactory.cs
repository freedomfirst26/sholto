namespace Sholto.Interface.Bench.Scratch;

public interface IHandScriptFactory
{
    IReadOnlyList<HandEvent> Create(ScratchProbeCase wind, double leadMs, double windEndMs, double liftMs, double ticksPerMs);
}
