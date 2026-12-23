using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Generates the scenario's tracks with <see cref="ISyntheticTrackWriter"/>; files already there are kept. The loaded track
/// is the sum of its four stems, as a real one is, so the decks' balancer accepts them.</summary>
public sealed class LoadStallFixtureWriter(ISyntheticTrackWriter writer, IStemManifestFile manifests) : ILoadStallFixtureWriter
{
    private const int PlayingSeed = 1;
    private const int VocalsSeed = 3;
    private const int DrumsSeed = 4;
    private const int BassSeed = 5;
    private const int OtherSeed = 6;

    private readonly ISyntheticTrackWriter _writer = writer;
    private readonly IStemManifestFile _manifests = manifests;

    /// <inheritdoc/>
    public void Write(LoadStallFixture fixture, LoadStallOptions options)
    {
        WriteIfMissing(fixture.PlayingTrack, options.PlayingTrackSeconds, PlayingSeed);
        WriteIfMissing(fixture.LoadedTrack, options.TrackSeconds, VocalsSeed, DrumsSeed, BassSeed, OtherSeed);
        WriteIfMissing(fixture.Stems.Vocals, options.TrackSeconds, VocalsSeed);
        WriteIfMissing(fixture.Stems.Drums, options.TrackSeconds, DrumsSeed);
        WriteIfMissing(fixture.Stems.Bass, options.TrackSeconds, BassSeed);
        WriteIfMissing(fixture.Stems.Other, options.TrackSeconds, OtherSeed);
        _manifests.Write(fixture.Stems, new StemSetManifest(StemManifestFile.FormatVersion, StemPaths.ModelDir, "generated",
            AudioFileDecoder.TargetSampleRate, (int)(options.TrackSeconds * AudioFileDecoder.TargetSampleRate),
            fixture.Stems.All.ToDictionary(path => Path.GetFileNameWithoutExtension(path), _ => 1f)));
    }

    private void WriteIfMissing(string path, double seconds, params int[] seeds)
    {
        if (File.Exists(path)) return;
        if (Path.GetDirectoryName(path) is { Length: > 0 } directory) Directory.CreateDirectory(directory);
        _writer.Write(path, seconds, seeds);
    }
}
