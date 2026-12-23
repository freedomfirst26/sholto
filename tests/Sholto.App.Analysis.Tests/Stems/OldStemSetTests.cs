using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.TestSupport.Logging;

namespace Sholto.App.Analysis.Tests.Stems;

/// <summary>What happens to stems made before a set had a manifest.</summary>
public sealed class OldStemSetTests : IDisposable
{
    private const string Track = "/music/a.mp3";
    private const int Frames = 10;
    private readonly string _dir = Directory.CreateTempSubdirectory("sholto-old-stems-").FullName;
    private readonly StemManifestFile _manifests = new();
    private readonly StemFilePresence _presence;
    private readonly RecordingLogFactory _logs = new();
    private readonly SeparatorStub _separator = new();

    public OldStemSetTests()
    {
        _presence = new StemFilePresence(_ => _dir, _manifests);
        Directory.CreateDirectory(Path.GetDirectoryName(Paths.Drums)!);
    }

    private StemPaths Paths => new(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private void WriteFiles(byte marker)
    {
        foreach (var path in Paths.All) File.WriteAllBytes(path, Enumerable.Repeat(marker, 44 + Frames * 4).ToArray());
    }

    private void WriteManifest(int version = StemManifestFile.FormatVersion, int frames = Frames) =>
        _manifests.Write(Paths, new StemSetManifest(version, "htdemucs", "ffmpeg", 44100, frames,
            new Dictionary<string, float> { ["drums"] = 1.5f, ["vocals"] = 1, ["bass"] = 1, ["other"] = 1 }));

    private CachingStemAnalysisStep Step() => new(_separator, _presence, _logs.Create("Stems"));

    private Task<StemPaths> Load() => Step().AnalyzeAsync(Track, new AnalysisReporter([]));

    [Fact]
    public async Task An_old_set_is_separated_again_once_and_the_new_one_is_then_used()
    {
        WriteFiles(1);
        _separator.OnRun = () =>
        {
            Assert.Equal(1, File.ReadAllBytes(Paths.Drums)[50]); // still the old set while the new one is made
            WriteFiles(2);
            WriteManifest();
        };

        Assert.Null(_presence.TryGet(Track));
        Assert.NotNull(_presence.TryGetOld(Track));
        await Load();
        await Load();

        Assert.Equal(1, _separator.Runs);
        Assert.NotNull(_presence.TryGet(Track));
        Assert.Null(_presence.TryGetOld(Track));
    }

    [Fact]
    public async Task A_failed_separation_leaves_the_old_set_and_plays_it()
    {
        WriteFiles(1);
        _separator.OnRun = () => throw new InvalidOperationException("no internet");

        Assert.Equal(Paths, await Load());

        Assert.Equal(1, File.ReadAllBytes(Paths.Drums)[50]);
        Assert.Contains(_logs.Lines, line => line.Message.Contains("no internet"));
    }

    [Fact]
    public async Task A_cancelled_separation_is_not_replaced_by_the_old_set()
    {
        WriteFiles(1);
        using var cancel = new CancellationTokenSource();
        _separator.OnRun = () => { cancel.Cancel(); cancel.Token.ThrowIfCancellationRequested(); };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Step().AnalyzeAsync(Track, new AnalysisReporter([]), cancel.Token));
    }

    [Fact]
    public async Task Without_the_separator_an_old_set_is_played_and_a_track_without_stems_gets_none()
    {
        _separator.IsAvailable = false;
        Assert.False(((IStemAnalysisStep)Step()).CanAnalyze(Track));

        WriteFiles(1);

        Assert.True(((IStemAnalysisStep)Step()).CanAnalyze(Track));
        Assert.Equal(Paths, await Load());
        Assert.Equal(0, _separator.Runs);
    }

    [Theory]
    [InlineData(2, Frames)] // a layout from a later version
    [InlineData(1, Frames + 1)] // not the files it was written for
    public void A_manifest_that_does_not_fit_is_not_trusted(int version, int frames)
    {
        WriteFiles(1);
        WriteManifest(version, frames);

        Assert.Null(_presence.TryGet(Track));
        Assert.NotNull(_presence.TryGetOld(Track));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{"formatVersion":1,"sampleCount":10,"divisors":{"drums":1}}""")]
    public void A_broken_manifest_is_not_trusted(string json)
    {
        WriteFiles(1);
        File.WriteAllText(Paths.Manifest, json);

        Assert.Null(_manifests.Read(Paths));
    }

    private sealed class SeparatorStub : IStemAnalysisStep
    {
        public string StepName => AnalysisSteps.Stems;
        public bool IsAvailable { get; set; } = true;
        public int Runs { get; private set; }
        public Action OnRun { get; set; } = () => { };

        public Task<StemPaths> AnalyzeAsync(string filePath, IAnalysisReporter reporter, CancellationToken ct = default)
        {
            Runs++;
            OnRun();
            return Task.FromResult(new StemPaths("/new"));
        }
    }
}
