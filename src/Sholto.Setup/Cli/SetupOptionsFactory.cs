using Sholto.App.Setup;

namespace Sholto.Setup.Cli;

/// <summary>
/// Builds sholto-setup's options from their defaults and one test switch: <c>SHOLTO_RELEASES_API</c>, when set,
/// replaces the GitHub releases endpoint, so <c>install</c> can be tried against a local server that answers
/// <c>&lt;api&gt;/latest</c> (or <c>&lt;api&gt;/tags/&lt;tag&gt;</c>) with a release JSON and serves the archive it names.
/// Nobody sets it in normal use. See "Testing the installer" in docs/developers.md.
/// </summary>
public sealed class SetupOptionsFactory : ISetupOptionsFactory
{
    public SetupOptions Create(string? releasesApi)
    {
        var options = new SetupOptions();
        if (!string.IsNullOrWhiteSpace(releasesApi)) options.ReleasesApi = releasesApi.Trim().TrimEnd('/');
        return options;
    }
}
