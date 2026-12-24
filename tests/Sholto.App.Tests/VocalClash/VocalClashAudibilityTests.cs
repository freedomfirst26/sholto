using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Decks;
using Sholto.App.Tests.Performance;
using Sholto.App.VocalClash;
using Sholto.Data.Messaging;
using Sholto.Data.VocalClash;
using Xunit;

namespace Sholto.App.Tests.VocalClash;

/// <summary>The vocal clash is raised only while both decks can be heard singing: real decks, the real snapshot reader
/// and the real forecaster. Both decks play at 120 BPM from 3 s with vocals over 20-30 s, an audible clash ahead.</summary>
public class VocalClashAudibilityTests
{
    private readonly PhaseDeckRig _rig = new();
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly RecordingHandler<VocalClashSpansChanged> _spans = new();
    private readonly RecordingHandler<VocalClashWarning> _warnings = new();
    private readonly SettableFrameClock _clock = new();
    private readonly IDeckSession _a;
    private readonly IDeckSession _b;
    private readonly VocalClashMonitor _monitor;

    public VocalClashAudibilityTests()
    {
        _a = Singer(stems: true);
        _b = Singer(stems: true);
        _bus.Subscribe(_spans);
        _bus.Subscribe(_warnings);
        var options = Options.Create(new VocalClashOptions());
        _monitor = new VocalClashMonitor(_clock, new DeckPair(_a, _b), new DeckVocalSnapshotReader(options), new VocalClashForecaster(options), _bus, options);
    }

    private IDeckSession Singer(bool stems)
    {
        var session = _rig.Create(120, 1.0, 3.0).Session;
        session.Analysis.Set<IReadOnlyList<VocalRegion>>([new VocalRegion(20, 30)]);
        if (stems) session.Analysis.Set(new StemPaths("v.wav", "d.wav", "b.wav", "o.wav"));
        return session;
    }

    private VocalClashState Tick()
    {
        _monitor.OnFrame(_clock.Now);
        return _warnings.Received[^1].State;
    }

    private void AssertNoClash()
    {
        Assert.Equal(VocalClashState.None, _warnings.Received[^1].State);
        Assert.Empty(_spans.Received.Last(s => s.Deck == 0).Spans);
        Assert.Empty(_spans.Received.Last(s => s.Deck == 1).Spans);
    }

    [Fact]
    public void Both_decks_singing_is_a_clash()
    {
        Assert.Equal(VocalClashState.Ahead, Tick());
        Assert.True(_spans.Received.Last(s => s.Deck == 0).Spans[0].Live);
    }

    [Fact]
    public void A_half_correction_on_both_decks_does_not_change_the_bars_to_the_clash()
    {
        Tick();
        var before = _warnings.Received[^1];
        _a.HalveBpm();
        _b.HalveBpm();

        Tick();

        Assert.Equal(9, before.BarsToClash);   // 17 s of 2 s bars
        Assert.Equal(before, _warnings.Received[^1]);
    }

    [Fact]
    public void Vocals_off_on_deck_A_clears_the_clash_and_back_on_brings_it_back()
    {
        Assert.Equal(VocalClashState.Ahead, Tick());

        _a.VocalsActive = false;
        Tick();
        AssertNoClash();

        _a.VocalsActive = true;
        Assert.Equal(VocalClashState.Ahead, Tick());
        Assert.NotEmpty(_spans.Received.Last(s => s.Deck == 0).Spans);
    }

    [Fact]
    public void Vocal_stem_turned_down_to_near_zero_clears_the_clash()
    {
        Assert.Equal(VocalClashState.Ahead, Tick());

        _b.VocalsLevel = 0.05;
        Tick();
        AssertNoClash();

        _b.VocalsLevel = 0.5;
        Assert.Equal(VocalClashState.Ahead, Tick());
    }

    [Fact]
    public void Vocal_stem_at_the_threshold_still_counts_as_heard()
    {
        _b.VocalsLevel = new VocalClashOptions().AudibleVocalLevel;

        Assert.Equal(VocalClashState.Ahead, Tick());
    }

    [Fact]
    public void Channel_fader_down_clears_the_clash()
    {
        Assert.Equal(VocalClashState.Ahead, Tick());

        _a.ChannelGain = 0.0;
        Tick();
        AssertNoClash();

        _a.ChannelGain = 1.0;
        Assert.Equal(VocalClashState.Ahead, Tick());
    }

    [Fact]
    public void A_deck_in_stem_less_playback_ignores_its_vocal_stem_switch()
    {
        var plain = Singer(stems: false);
        var options = Options.Create(new VocalClashOptions());
        var monitor = new VocalClashMonitor(_clock, new DeckPair(_a, plain), new DeckVocalSnapshotReader(options), new VocalClashForecaster(options), _bus, options);
        monitor.OnFrame(_clock.Now);
        Assert.Equal(VocalClashState.Ahead, _warnings.Received[^1].State);

        plain.VocalsActive = false;
        plain.VocalsLevel = 0.0;
        monitor.OnFrame(_clock.Now);

        Assert.Equal(VocalClashState.Ahead, _warnings.Received[^1].State);
    }
}
