using System.Globalization;
using System.Text;
using System.Text.Json;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Scenario;
using Sholto.Interface.Bench.Tests.Rendering;
using Sholto.TestSupport.Decks;

namespace Sholto.Interface.Bench.Tests.Headless;

/// <summary>Key lock end to end: a 1000 Hz tone loaded through the real command path, the FLX4 tempo fader moved to
/// ±8 % on the ±10 % range, rendered offline and measured. With Key lock on (the default) the tone stays at 1000 Hz;
/// with it turned off by the KEY SHIFT pad 1 press it plays as vinyl (1080 / 920 Hz). The playhead runs at the
/// fader's speed either way. The fixture is 44.1 kHz so the deck takes the in-memory provider (a 48 kHz file would
/// stream, with no varispeed at all).</summary>
public sealed class HeadlessKeyLockRenderTests : IDisposable
{
    private const int SourceRate = 44100;
    private const double ToneHz = 1000;
    private const double ToneSeconds = 10;
    private const double RenderSeconds = 3;
    private const double MeasureFromSeconds = 1.5;
    private const double MeasureToSeconds = 2.5;
    private const double ToleranceHz = 2;
    private const double FaderPlus8 = 0.9;
    private const double FaderMinus8 = 0.1;
    private const double PlayheadToleranceSeconds = 0.010;
    private const double MinSearchHz = 800;
    private const double MaxSearchHz = 1200;

    // FLX4 deck 1 pad channel (1-indexed, as the mapping reads it) and the KEY SHIFT page's pad 1 note
    // (DdjFlx4Options.PadDeck0Channel / PadKeyShiftNoteBase).
    private const int PadDeck0Channel = 8;
    private const int KeyShiftPad1Note = 0x70;

    private readonly string _tone = Path.Combine(Path.GetTempPath(), $"tone1k-{Guid.NewGuid():N}.wav");
    private readonly string _out = Path.Combine(Path.GetTempPath(), $"keylock-{Guid.NewGuid():N}.wav");
    private readonly PitchMeter _meter = new();

    public HeadlessKeyLockRenderTests() => new ToneFixture(ToneHz, ToneSeconds, SourceRate).WriteWav(_tone);

    public void Dispose()
    {
        File.Delete(_tone);
        File.Delete(_out);
    }

    [Fact]
    public void Key_lock_on_by_default_keeps_1000_Hz_at_plus_8_percent()
    {
        using var session = Render(FaderPlus8, keyLockOff: false);

        AssertPitch(1000);
        Assert.True(session.Deck1.KeyLock, "Key lock is not on by default");
    }

    [Fact]
    public void Key_lock_off_plays_1080_Hz()
    {
        using var session = Render(FaderPlus8, keyLockOff: true);

        AssertPitch(1080);
        Assert.False(session.Deck1.KeyLock, "KEY SHIFT pad 1 did not turn Key lock off");
    }

    [Fact]
    public void Minus_8_percent_key_lock_on_keeps_1000_Hz()
    {
        using var session = Render(FaderMinus8, keyLockOff: false);

        AssertPitch(1000);
    }

    [Fact]
    public void Minus_8_percent_key_lock_off_plays_920_Hz()
    {
        using var session = Render(FaderMinus8, keyLockOff: true);

        AssertPitch(920);
    }

    [Fact]
    public void Playhead_runs_at_1_08()
    {
        using var session = Render(FaderPlus8, keyLockOff: false);

        var wav = new RenderedWav(_out);
        double renderedSeconds = (double)wav.Left.Length / wav.SampleRate;
        double playedSeconds = (double)session.Deck1.PositionFrames / wav.SampleRate;
        double expected = 1.08 * renderedSeconds;
        Assert.True(Math.Abs(playedSeconds - expected) <= PlayheadToleranceSeconds,
            $"playhead at {playedSeconds:F4} s after {renderedSeconds:F4} s rendered; expected {expected:F4} s (1.08x)");
    }

    private HeadlessSession Render(double fader, bool keyLockOff)
    {
        var actions = new StringBuilder();
        actions.Append("{ \"action\": \"load\", \"deck\": 1, \"track\": ").Append(JsonSerializer.Serialize(_tone)).Append(", \"value\": 1.0 }, ");
        actions.Append("{ \"action\": \"gesture\", \"event\": \"CycleTempoRange\", \"deck\": 1 }, ");
        if (keyLockOff)
            actions.Append("{ \"action\": \"midi\", \"midiChannel\": ").Append(PadDeck0Channel.ToString(CultureInfo.InvariantCulture))
                .Append(", \"note\": ").Append(KeyShiftPad1Note.ToString(CultureInfo.InvariantCulture)).Append(", \"deck\": 1 }, ");
        actions.Append("{ \"action\": \"gesture\", \"event\": \"TempoMoved\", \"deck\": 1, \"value\": ")
            .Append(fader.ToString(CultureInfo.InvariantCulture)).Append(" }, ");
        actions.Append("{ \"action\": \"wait\", \"seconds\": ").Append(RenderSeconds.ToString(CultureInfo.InvariantCulture)).Append(" }");
        var scenario = new ScenarioFactory().Create("{ \"actions\": [ " + actions + " ] }");

        return new HeadlessTestHostFactory().Create().Create().RunScenario(scenario, _out);
    }

    private void AssertPitch(double expectedHz)
    {
        var wav = new RenderedWav(_out);
        int from = (int)(MeasureFromSeconds * wav.SampleRate);
        int to = (int)(MeasureToSeconds * wav.SampleRate);
        Assert.True(wav.Left.Length >= to, $"render too short ({wav.Left.Length} frames)");
        double hz = _meter.DominantHz(wav.Left.AsSpan(from, to - from), wav.SampleRate, MinSearchHz, MaxSearchHz);
        Assert.True(Math.Abs(hz - expectedHz) <= ToleranceHz, $"dominant {hz:F2} Hz, expected {expectedHz} ± {ToleranceHz} Hz");
    }
}
