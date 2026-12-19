namespace Sholto.App.Setup;

/// <summary>Builds the <see cref="SetupOptions"/> sholto-setup runs with: the defaults, except that a non-blank
/// <c>SHOLTO_RELEASES_API</c> replaces <see cref="SetupOptions.ReleasesApi"/>. That is the test switch: it points the
/// installer at a local stand-in for GitHub's releases API (docs/developers.md, "Testing the installer").</summary>
public sealed class SetupOptionsFactory : ISetupOptionsFactory
{
    public SetupOptions Create(string? releasesApi)
    {
        var options = new SetupOptions();
        if (!string.IsNullOrWhiteSpace(releasesApi)) options.ReleasesApi = releasesApi.Trim().TrimEnd('/');
        return options;
    }
}
