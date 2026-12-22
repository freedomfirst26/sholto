using System.Globalization;
using System.Text;
using System.Text.Json;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Scenario;
using Sholto.Interface.Bench.Tests.Rendering;

namespace Sholto.Interface.Bench.Tests.Headless;

/// <summary>Beat FX end to end through the real FLX4 MIDI path and the Bench headless host: LEVEL/DEPTH fully up
/// (<c>B4 02 7F</c>), FX SELECT once to Reverb (<c>94 63 7F</c>), CH SELECT (<c>94 10</c>/<c>94 11</c>), FX ON
/// (<c>94 47 7F</c>), with deck 1 playing a 1 s 1 kHz burst and then silence. Deck 2 stays empty, so the master render
/// is deck 1's sound.</summary>
public sealed class HeadlessBeatFxRenderTests : IDisposable
{
    private const double ToneHz = 1000;
    private const double BurstSeconds = 1.0;
    private const double TrackSeconds = 20;

    // Wire channel 4 (status 0x94 / 0xB4) is midi channel 5 as the mapping reads it (DdjFlx4Options.BeatFxMidiChannel).
    private const int BeatFxChannel = 5;
    private const int LevelCc = 0x02;
    private const int FxSelectNextNote = 0x63;
    private const int ChannelDeck1Note = 0x10;
    private const int ChannelDeck2Note = 0x11;
    private const int FxOnNote = 0x47;

    // The tail window: well after the burst stops, while a reverb still rings.
    private const double TailFromSeconds = 1.3;
    private const double TailToSeconds = 3.0;
    private const double TailRenderSeconds = 3.0;
    // The tail must beat the dry render by at least -60 dBFS of mean power (the dry tail is silence).
    private const double MinTailEnergy = 1e-6;

    // (c): the unit on for 2 s, then off; 9 s later (past the 8 s tail) the rack idles.
    private const double OnSeconds = 2.0;
    private const double IdleAfterOffSeconds = 9.0;
    private const double IdleCompareSeconds = 1.0;

    private readonly string _track = Path.Combine(Path.GetTempPath(), $"burst1k-{Guid.NewGuid():N}.wav");
    private readonly string _out = Path.Combine(Path.GetTempPath(), $"beatfx-{Guid.NewGuid():N}.wav");

    public HeadlessBeatFxRenderTests() => new ToneFixture(ToneHz, TrackSeconds, burstSeconds: BurstSeconds).WriteWav(_track);

    public void Dispose()
    {
        File.Delete(_track);
        File.Delete(_out);
    }

    [Fact]
    public void Reverb_on_deck_1_leaves_a_tail_after_the_burst()
    {
        var dry = Render(Actions(fxOn: false, ChannelDeck1Note, Wait(TailRenderSeconds)));
        var wet = Render(Actions(fxOn: true, ChannelDeck1Note, Wait(TailRenderSeconds)));

        double dryTail = Energy(dry, TailFromSeconds, TailToSeconds);
        double wetTail = Energy(wet, TailFromSeconds, TailToSeconds);
        Assert.True(wetTail > dryTail + MinTailEnergy,
            $"tail energy with Reverb on {wetTail:G4} is not above the dry {dryTail:G4}");
    }

    [Fact]
    public void Reverb_on_deck_2_leaves_deck_1_bit_identical()
    {
        var dry = Render(Actions(fxOn: false, ChannelDeck2Note, Wait(TailRenderSeconds)));
        var other = Render(Actions(fxOn: true, ChannelDeck2Note, Wait(TailRenderSeconds)));

        Assert.Equal(dry.Length, other.Length);
        Assert.True(dry.AsSpan().SequenceEqual(other), "deck 1 changed while Beat FX played on deck 2");
    }

    [Fact]
    public void Nine_seconds_after_FX_off_deck_1_is_bit_identical_to_dry()
    {
        double total = OnSeconds + IdleAfterOffSeconds + IdleCompareSeconds;
        var dry = Render(Actions(fxOn: false, ChannelDeck1Note, Wait(total)));
        var off = Render(Actions(fxOn: true, ChannelDeck1Note,
            Wait(OnSeconds) + ", " + Note(FxOnNote) + ", " + Wait(IdleAfterOffSeconds + IdleCompareSeconds)));

        Assert.Equal(dry.Length, off.Length);
        int from = (int)((OnSeconds + IdleAfterOffSeconds) * ToneFixture.SampleRate);
        // Sanity: with the unit on, the two renders differ (the reverb really ran).
        Assert.False(dry.AsSpan(0, from).SequenceEqual(off.AsSpan(0, from)), "the reverb never changed deck 1");
        Assert.True(dry.AsSpan(from).SequenceEqual(off.AsSpan(from)), "deck 1 is not dry 9 s after FX off");
    }

    private string Actions(bool fxOn, int channelNote, string tail)
    {
        var a = new StringBuilder();
        a.Append("{ \"action\": \"load\", \"deck\": 1, \"track\": ").Append(JsonSerializer.Serialize(_track)).Append(", \"value\": 1.0 }, ");
        a.Append("{ \"action\": \"midi\", \"midiChannel\": ").Append(Num(BeatFxChannel)).Append(", \"cc\": ").Append(Num(LevelCc))
            .Append(", \"ccValue\": 127 }, ");
        a.Append(Note(FxSelectNextNote)).Append(", ");
        a.Append(Note(channelNote)).Append(", ");
        if (fxOn) a.Append(Note(FxOnNote)).Append(", ");
        a.Append(tail);
        return a.ToString();
    }

    private static string Note(int note) =>
        "{ \"action\": \"midi\", \"midiChannel\": " + Num(BeatFxChannel) + ", \"note\": " + Num(note) + " }";

    private static string Wait(double seconds) =>
        "{ \"action\": \"wait\", \"seconds\": " + seconds.ToString(CultureInfo.InvariantCulture) + " }";

    private static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);

    private float[] Render(string actions)
    {
        var scenario = new ScenarioFactory().Create("{ \"actions\": [ " + actions + " ] }");
        using (new HeadlessTestHostFactory().Create().Create().RunScenario(scenario, _out)) { }
        return new RenderedWav(_out).Left;
    }

    private static double Energy(float[] samples, double fromSeconds, double toSeconds)
    {
        int from = (int)(fromSeconds * ToneFixture.SampleRate);
        int to = (int)(toSeconds * ToneFixture.SampleRate);
        Assert.True(samples.Length >= to, $"render too short ({samples.Length} frames)");
        double sum = 0;
        for (int i = from; i < to; i++) sum += samples[i] * (double)samples[i];
        return sum / (to - from);
    }
}
