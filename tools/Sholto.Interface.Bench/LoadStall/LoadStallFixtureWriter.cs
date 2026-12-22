namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Generates the scenario's tracks with <see cref="ISyntheticTrackWriter"/>; files already there are kept.</summary>
public sealed class LoadStallFixtureWriter(ISyntheticTrackWriter writer) : ILoadStallFixtureWriter
{
    private const int PlayingSeed = 1;
    private const int LoadedSeed = 2;
    private const int VocalsSeed = 3;
    private const int DrumsSeed = 4;
    private const int BassSeed = 5;
    private const int OtherSeed = 6;

    private readonly ISyntheticTrackWriter _writer = writer;

    /// <inheritdoc/>
    public void Write(LoadStallFixture fixture, LoadStallOptions options)
    {
        WriteIfMissing(fixture.PlayingTrack, options.PlayingTrackSeconds, PlayingSeed);
        WriteIfMissing(fixture.LoadedTrack, options.TrackSeconds, LoadedSeed);
        WriteIfMissing(fixture.Stems.Vocals, options.TrackSeconds, VocalsSeed);
        WriteIfMissing(fixture.Stems.Drums, options.TrackSeconds, DrumsSeed);
        WriteIfMissing(fixture.Stems.Bass, options.TrackSeconds, BassSeed);
        WriteIfMissing(fixture.Stems.Other, options.TrackSeconds, OtherSeed);
    }

    private void WriteIfMissing(string path, double seconds, int seed)
    {
        if (File.Exists(path)) return;
        if (Path.GetDirectoryName(path) is { Length: > 0 } directory) Directory.CreateDirectory(directory);
        _writer.Write(path, seconds, seed);
    }
}
