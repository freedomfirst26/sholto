namespace Sholto.App.Setup;

/// <summary>Builds the <see cref="SetupOptions"/> sholto-setup runs with.</summary>
public interface ISetupOptionsFactory
{
    /// <summary>The defaults, with <paramref name="releasesApi"/> (the <c>SHOLTO_RELEASES_API</c> test switch) in place
    /// of <see cref="SetupOptions.ReleasesApi"/> when it is not blank.</summary>
    SetupOptions Create(string? releasesApi);
}
