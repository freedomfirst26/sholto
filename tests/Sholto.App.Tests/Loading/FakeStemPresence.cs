using Sholto.App.Analysis.Stems;

namespace Sholto.App.Tests.Loading;

/// <summary>A stem cache that holds exactly the files it is told about.</summary>
internal sealed class FakeStemPresence(params string[] cached) : IStemPresence
{
    private readonly HashSet<string> _cached = [.. cached];

    public StemPaths? TryGet(string filePath) => _cached.Contains(filePath) ? new StemPaths("/cache" + filePath) : null;

    public StemPaths? TryGetOld(string filePath) => null;
}
