using Microsoft.Extensions.Options;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Timing;
using Sholto.Data.Health;

namespace Sholto.App.Audio.Native.Tests;

public sealed class NativeAudioEngineTests
{
    private readonly NativeHarness _harness = new();

    [Fact]
    public void A_card_that_will_not_open_falls_back_to_the_default_one()
    {
        _harness.Api.Devices.Add(new NativeDeviceInfo("Club", 2, false));
        _harness.Api.RefusedDevices.Add("Club");

        var route = Engine().Start("Club");

        Assert.Equal(["Club 2ch", "Speakers 2ch"], _harness.Api.Opened);
        Assert.Equal("Speakers", route.DeviceName);
        Assert.Contains("'Club' could not be opened", route.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void No_card_at_all_that_opens_tells_the_DJ()
    {
        _harness.Api.RefusedDevices.Add("Speakers");
        var engine = Engine();

        Assert.Throws<InvalidOperationException>(() => engine.Start(null));

        Assert.False(engine.IsRunning);
        Assert.IsType<AudioEngineNotice>(Assert.Single(_harness.Events.Published));
    }

    [Fact]
    public void Disposing_stops_the_device_then_destroys_and_gives_the_buffers_back()
    {
        var engine = Engine();
        engine.Start(null);
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Deck.Unload();

        engine.Dispose();

        Assert.Single(_harness.Pool.Returned);
        Assert.False(_harness.Deck.IsReady);
    }

    private NativeAudioEngine Engine() => new(
        _harness.Session, [_harness.Deck], [], new NoPipeWire(), new NoControllerCard(), new NoDecodingEngine(),
        Options.Create(new AudioOutputOptions()), Options.Create(new AudioTimingOptions()), new SilentTimingReporter(),
        _harness.Events, _harness.Logs.Create("AudioEngine"));
}
