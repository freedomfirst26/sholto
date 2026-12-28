using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.Timing;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>A library that will not do gives no engine (the app then shows the window that says so), and one line in the
/// log that says why.</summary>
public sealed class RefusalTests : IDisposable
{
    private readonly RecordingLogFactory _logs = new();
    private readonly FakeNativeEngineApi _api = new();
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("sholto-library-");

    public RefusalTests() => File.WriteAllText(Path.Combine(_folder.FullName, EngineLibraryFile.FileName), "the library");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void A_library_that_will_do_is_used()
    {
        _api.Sizes = Sizes();

        var selection = Select();

        Assert.NotNull(selection.Audio);
    }

    [Theory]
    [InlineData("missing", "could not be loaded")]
    [InlineData("version", "interface version")]
    [InlineData("sizes", "struct sizes differ")]
    [InlineData("create", "would not create")]
    [InlineData("no file", "could not be read")]
    [InlineData("wrong file", "has SHA-256")]
    public void A_refused_library_gives_no_engine(string fault, string logged)
    {
        _api.Sizes = Sizes();
        if (fault == "missing") _api.LoadFailure = new DllNotFoundException("sholto_engine");
        if (fault == "version") _api.Version = NativeMethods.SH_ABI_VERSION + 1;
        if (fault == "sizes") _api.Sizes[0]++;
        if (fault == "create") _api.Fail["create"] = NativeMethods.SH_ERR_ARG;
        var file = Path.Combine(_folder.FullName, EngineLibraryFile.FileName);
        if (fault == "no file") File.Delete(file);
        if (fault == "wrong file") File.WriteAllText(file, "another library");

        var selection = Select();

        Assert.Null(selection.Audio);
        var line = Assert.Single(_logs.Lines);
        Assert.Equal(LogLevel.Error, line.Level);
        Assert.Contains(logged, line.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void This_side_lays_the_structs_out_as_the_frozen_interface_says() =>
        Assert.Equal(new uint[] { 200, 240, 264, 272, 24, 40, 56, 96, 24 }, Sizes());

    private uint[] Sizes() => [.. new NativeEngineProbe(_api, ConfigFactory()).ExpectedSizes()];

    private NativeAudioSelection Select() => new NativeAudioFactory(
        Options.Create(new GainStagingOptions()), Options.Create(new VarispeedOptions()), Options.Create(new KeyLockOptions()),
        Options.Create(new LoopOptions()), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()),
        Options.Create(new PadEffectOptions()), Options.Create(new AudioTimingOptions()), Options.Create(new MixRecordingOptions()),
        new EngineLibraryFile(_folder.FullName, Sha256("the library")), _logs).Create(_api);

    private string Sha256(string content) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private NativeEngineConfigFactory ConfigFactory() => new(
        Options.Create(new GainStagingOptions()), Options.Create(new VarispeedOptions()), Options.Create(new KeyLockOptions()),
        Options.Create(new LoopOptions()), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()),
        Options.Create(new PadEffectOptions()), Options.Create(new AudioTimingOptions()), Options.Create(new MixRecordingOptions()));
}
