using Sholto.Interface.Bench.Vectors;

namespace Sholto.Interface.Bench.Tests.Vectors;

/// <summary>The reference vectors the Rust sound engine is checked against must be the same every time they are written.</summary>
public sealed class VectorExportTests : IDisposable
{
    private const long SizeLimit = 30L * 1024 * 1024;

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"bench-vectors-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Export_Twice_WritesIdenticalBytes_UnderTheSizeLimit()
    {
        string first = Path.Combine(_root, "first");
        string second = Path.Combine(_root, "second");

        var summary = new VectorExporterFactory().Create().Export(first);
        new VectorExporterFactory().Create().Export(second);

        var names = Files(first);
        Assert.Equal(summary.Files, names.Length);
        Assert.Equal(names, Files(second));
        foreach (string name in names)
        {
            Assert.True(File.ReadAllBytes(Path.Combine(first, name)).AsSpan()
                .SequenceEqual(File.ReadAllBytes(Path.Combine(second, name))), $"{name} differs between two exports");
        }
        Assert.InRange(summary.Bytes, 1, SizeLimit);
    }

    private string[] Files(string directory) =>
        [.. Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(directory, f))
            .Order(StringComparer.Ordinal)];
}
