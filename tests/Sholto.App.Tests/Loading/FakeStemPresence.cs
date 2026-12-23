using Sholto.App.Analysis.Stems;

namespace Sholto.App.Tests.Loading;

/// <summary>A stem cache that holds exactly the files it is told about.</summary>
internal sealed class FakeStemPresence(params string[] cached) : IStemPresence
{
    private readonly HashSet<string> _cached = [.. cached];

    /// <summary>Files whose stems are from before sets had a manifest.</summary>
    public string[] Old { get; init; } = [];

    public StemPaths? TryGetOld(string filePath) => Old.Contains(filePath) ? new StemPaths("/old" + filePath) : null;

    public StemPaths? TryGet(string filePath) => _cached.Contains(filePath) ? new StemPaths("/cache" + filePath) : null;
}
