using Sholto.App;

namespace Sholto.Host.Configuration;

/// <summary>Builds the scratch options.</summary>
public interface IScratchOptionsFactory
{
    ScratchOptions Create();
}
