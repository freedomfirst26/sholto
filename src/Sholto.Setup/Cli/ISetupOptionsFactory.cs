using Sholto.App.Setup;

namespace Sholto.Setup.Cli;

/// <summary>Builds sholto-setup's options.</summary>
public interface ISetupOptionsFactory
{
    /// <summary>The defaults, with the releases endpoint replaced by <paramref name="releasesApi"/> when it is set.</summary>
    SetupOptions Create(string? releasesApi);
}
