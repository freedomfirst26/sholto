using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Releases;

/// <summary>Finds a release through GitHub's REST API (<c>releases/latest</c>, or <c>releases/tags/&lt;tag&gt;</c> for a
/// release candidate, which <c>latest</c> skips) and picks the asset named exactly <see cref="SetupOptions.LinuxArchive"/>.</summary>
public sealed class GitHubReleaseFinder(HttpClient http, ISetupConsole console, IReleaseAssetFactory assets, SetupOptions options)
    : IReleaseFinder
{
    private const string GitHubJson = "application/vnd.github+json";

    private readonly HttpClient _http = http;
    private readonly ISetupConsole _console = console;
    private readonly IReleaseAssetFactory _assets = assets;
    private readonly SetupOptions _options = options;

    public async Task<ReleaseAsset?> FindAsync(string? tag, CancellationToken ct)
    {
        var what = tag is null ? "the latest release" : "release " + tag;
        _console.Info($"finding {what}...");

        var url = tag is null
            ? $"{_options.ReleasesApi}/latest"
            : $"{_options.ReleasesApi}/tags/{Uri.EscapeDataString(tag)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd(_options.UserAgent);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(GitHubJson));

        string body;
        try
        {
            using var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return Refused(response.StatusCode, tag, what);
            body = await response.Content.ReadAsStringAsync(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException
                                   || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            _console.Warn($"could not reach GitHub to find {what}: {ex.Message}");
            return null;
        }

        return Pick(body, what);
    }

    private ReleaseAsset? Refused(HttpStatusCode status, string? tag, string what)
    {
        var releases = _options.ReleasesPage;
        switch (status)
        {
            case HttpStatusCode.NotFound:
                _console.Warn(tag is null ? $"no release yet - see {releases}" : $"no release {tag} - see {releases}");
                break;
            case HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests:
                _console.Warn("GitHub's rate limit for this address is used up (60 requests an hour) - try again later");
                break;
            default:
                _console.Warn($"could not reach GitHub to find {what}: HTTP {(int)status}");
                break;
        }

        return null;
    }

    private ReleaseAsset? Pick(string body, string what)
    {
        try
        {
            var asset = _assets.Create(body, _options.LinuxArchive, out var tag);
            if (asset is not null) return asset;

            _console.Warn($"release {tag} has no {_options.LinuxArchive} - see {_options.ReleasesPage}");
            return null;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            _console.Warn($"GitHub's answer about {what} could not be read: {ex.Message}");
            return null;
        }
    }
}
