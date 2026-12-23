using System.Text.Json;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Generates the scenario's tracks with <see cref="ISyntheticTrackWriter"/>; files already there are kept.</summary>
public sealed class LoadStallFixtureWriter(ISyntheticTrackWriter writer) : ILoadStallFixtureWriter
{
    private const int PlayingSeed = 1;
    private const int VocalsSeed = 3;
    private const int DrumsSeed = 4;
    private const int BassSeed = 5;
    private const int OtherSeed = 6;

    private readonly ISyntheticTrackWriter _writer = writer;

    /// <inheritdoc/>
    public void Write(LoadStallFixture fixture, LoadStallOptions options)
    {
        WriteIfMissing(fixture.PlayingTrack, options.PlayingTrackSeconds, PlayingSeed);
        // The loaded track is its stems' sum, as a real one is: the balancer refuses stems of some other track.
        WriteIfMissing(fixture.LoadedTrack, options.TrackSeconds, VocalsSeed, DrumsSeed, BassSeed, OtherSeed);
        WriteIfMissing(fixture.Stems.Vocals, options.TrackSeconds, VocalsSeed);
        WriteIfMissing(fixture.Stems.Drums, options.TrackSeconds, DrumsSeed);
        WriteIfMissing(fixture.Stems.Bass, options.TrackSeconds, BassSeed);
        WriteIfMissing(fixture.Stems.Other, options.TrackSeconds, OtherSeed);
        var stems = fixture.Stems;
        long samples = (long)(options.TrackSeconds * AudioFileDecoder.TargetSampleRate);
        File.WriteAllText(stems.Manifest, JsonSerializer.Serialize(new StemSetManifest(StemSetManifest.CurrentVersion, StemPaths.ModelDir,
            AudioFileDecoder.TargetSampleRate, samples, "generated", new StemDivisors(1, 1, 1, 1))));
    }

    private void WriteIfMissing(string path, double seconds, params int[] seeds)
    {
        if (File.Exists(path)) return;
        if (Path.GetDirectoryName(path) is { Length: > 0 } directory) Directory.CreateDirectory(directory);
        _writer.WriteSum(path, seconds, seeds);
    }
}
