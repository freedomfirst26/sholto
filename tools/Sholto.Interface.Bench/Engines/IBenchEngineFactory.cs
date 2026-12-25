namespace Sholto.Interface.Bench.Engines;

/// <summary>Builds a fresh offline engine.</summary>
public interface IBenchEngineFactory
{
    IBenchEngine Create();
}
