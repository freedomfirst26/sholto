using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.Timing;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>A library that will not do selects the C# engine, with a line in the log and one message.</summary>
public sealed class FallbackTests
{
    private readonly RecordingLogFactory _logs = new();
    private readonly FakeNativeEngineApi _api = new();

    [Fact]
    public void The_C_sharp_engine_is_the_default() =>
        Assert.Equal(AudioEngineKind.Managed, new AudioEngineOptions().Engine);

    [Fact]
    public void A_library_that_will_do_is_used()
    {
        _api.Sizes = Sizes();

        var selection = Select();

        Assert.NotNull(selection.Audio);
        Assert.Null(selection.Refusal);
    }

    [Theory]
    [InlineData("missing", "could not be loaded")]
    [InlineData("version", "interface version")]
    [InlineData("sizes", "struct sizes differ")]
    [InlineData("create", "would not create")]
    public void A_refused_library_selects_the_C_sharp_engine(string fault, string logged)
    {
        _api.Sizes = Sizes();
        if (fault == "missing") _api.LoadFailure = new DllNotFoundException("sholto_engine");
        if (fault == "version") _api.Version = NativeMethods.SH_ABI_VERSION + 1;
        if (fault == "sizes") _api.Sizes[0]++;
        if (fault == "create") _api.Fail["create"] = NativeMethods.SH_ERR_ARG;

        var selection = Select();

        Assert.Null(selection.Audio);
        Assert.NotNull(selection.Refusal);
        var line = Assert.Single(_logs.Lines);
        Assert.Equal(LogLevel.Warn, line.Level);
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
        _logs).Create(_api);

    private NativeEngineConfigFactory ConfigFactory() => new(
        Options.Create(new GainStagingOptions()), Options.Create(new VarispeedOptions()), Options.Create(new KeyLockOptions()),
        Options.Create(new LoopOptions()), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()),
        Options.Create(new PadEffectOptions()), Options.Create(new AudioTimingOptions()), Options.Create(new MixRecordingOptions()));
}
