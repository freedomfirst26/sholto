using Sholto.App.Analysis.Stems;
using Sholto.StemWorker.Output;
using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>The files the worker leaves, read by the app.</summary>
public sealed class StemSetWriteTests : IDisposable
{
    private readonly StemRoundTripRig _rig = new();
    private readonly StemManifestFile _manifests = new();

    public void Dispose() => _rig.Dispose();

    private static SeparatedStems Stems(float drums, int length = 100)
    {
        var channels = Enumerable.Range(0, 8).Select(_ => Enumerable.Repeat(0.25f, length).ToArray()).ToArray();
        channels[1][3] = -drums;
        return new SeparatedStems(channels, length);
    }

    [Fact]
    public void The_manifest_holds_what_each_stem_was_divided_by()
    {
        _rig.Write(Stems(drums: 2f));

        var manifest = _manifests.Read(_rig.Paths)!;

        Assert.Equal((1, "htdemucs", "ffmpeg", 44100, 100),
            (manifest.FormatVersion, manifest.Model, manifest.Decoder, manifest.SampleRate, manifest.SampleCount));
        Assert.Equal(1.01f * 2f, manifest.Divisors["drums"]);
        Assert.All(["vocals", "bass", "other"], stem => Assert.Equal(1f, manifest.Divisors[stem]));
        Assert.Equal(manifest.Divisors["drums"], manifest.DivisorOf(_rig.Paths.Drums));
    }

    [Fact]
    public void A_newer_set_replaces_an_older_one_and_leaves_no_partial_files()
    {
        _rig.Write(Stems(drums: 2f));
        _rig.Write(Stems(drums: 3f, length: 50));

        Assert.Equal(50, _manifests.Read(_rig.Paths)!.SampleCount);
        Assert.Equal(5, Directory.GetFiles(Path.GetDirectoryName(_rig.Paths.Drums)!).Length);
    }

    [Fact]
    public void A_write_that_fails_leaves_the_older_set_as_it_was()
    {
        _rig.Write(Stems(drums: 2f));
        var before = _rig.Paths.All.Select(File.ReadAllBytes).ToArray();
        var broken = Stems(drums: 3f);
        broken.Channels[7] = new float[10]; // the last stem's right channel is too short, so writing it throws

        Assert.ThrowsAny<Exception>(() => _rig.Write(broken));

        Assert.Equal(before, _rig.Paths.All.Select(File.ReadAllBytes).ToArray());
        Assert.NotNull(_manifests.Read(_rig.Paths));
        Assert.Equal(5, Directory.GetFiles(Path.GetDirectoryName(_rig.Paths.Drums)!).Length);
    }
}
