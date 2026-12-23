using Sholto.App.Analysis.Stems;

namespace Sholto.App.Analysis.Tests.Stems;

/// <summary>Which stem folders count as today's sets, and which as old ones to separate again.</summary>
public sealed class StemSetManifestReaderTests : IDisposable
{
    private const string Good =
        """{ "version": 1, "model": "htdemucs", "sampleRate": 44100, "samples": 25, "decoder": "ffmpeg", "divisors": { "drums": 1.515, "bass": 1, "other": 1.05, "vocals": 1 } }""";

    private readonly string _dir = Directory.CreateTempSubdirectory("sholto-manifest-").FullName;
    private readonly StemSetManifestReader _reader = new();

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private StemPaths Set(string? manifest, int bytes = 144)
    {
        var paths = new StemPaths(_dir);
        Directory.CreateDirectory(Path.GetDirectoryName(paths.Vocals)!);
        foreach (var stem in paths.All) File.WriteAllBytes(stem, new byte[bytes]);
        if (manifest is not null) File.WriteAllText(paths.Manifest, manifest);
        return paths;
    }

    private StemFilePresence Presence() => new(_ => _dir, _reader);

    [Fact]
    public void A_set_with_a_manifest_is_read_and_present()
    {
        var paths = Set(Good);

        Assert.Equal(new StemDivisors(Drums: 1.515f, Bass: 1, Other: 1.05f, Vocals: 1), _reader.TryRead(paths)!.Divisors);
        Assert.Equal(paths, Presence().TryGet("/a.mp3"));
        Assert.Null(Presence().TryGetOld("/a.mp3"));
    }

    public static TheoryData<string?> Untrusted =>
    [
        null,
        "",
        "{ not json",
        "null",
        Good.Replace("\"version\": 1", "\"version\": 2"),
        Good.Replace("\"drums\": 1.515, ", ""),
        Good.Replace("1.515", "0.5"),
        """{ "version": 1, "samples": 25 }""",
    ];

    [Theory]
    [MemberData(nameof(Untrusted))]
    public void A_set_without_a_valid_manifest_is_an_old_one(string? manifest)
    {
        var paths = Set(manifest);

        Assert.Null(_reader.TryRead(paths));
        Assert.Null(Presence().TryGet("/a.mp3"));
        Assert.Equal(paths, Presence().TryGetOld("/a.mp3"));
    }

    [Fact]
    public void Stem_files_cut_short_are_not_trusted()
    {
        Assert.Null(_reader.TryRead(Set(Good, bytes: 50)));
    }

    [Fact]
    public void A_missing_stem_file_is_no_set_at_all()
    {
        File.Delete(Set(Good).Bass);

        Assert.Null(Presence().TryGet("/a.mp3"));
        Assert.Null(Presence().TryGetOld("/a.mp3"));
    }
}
