using Sholto.App.Audio;

namespace Sholto.Host.Configuration;

/// <summary>Builds the loop options.</summary>
public interface ILoopOptionsFactory
{
    LoopOptions Create();
}
