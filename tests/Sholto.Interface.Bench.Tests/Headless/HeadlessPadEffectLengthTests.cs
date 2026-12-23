using System.Text.Json;
using Sholto.Interface.Bench.Scenario;
using Sholto.Interface.Bench.Tests.Rendering;

namespace Sholto.Interface.Bench.Tests.Headless;

/// <summary>BEAT ◀ ▶ end to end through the real FLX4 MIDI path: deck 1 plays one short burst with the PAD FX1 echo
/// pad held, and the time to the echo's first repeat is measured in the render. Doubling or halving the length doubles
/// or halves that time.</summary>
public sealed class HeadlessPadEffectLengthTests : IDisposable
{
    private const double ToneHz = 1000;
    private const double BurstSeconds = 0.05;
    private const double TrackSeconds = 10;
    private const double RenderSeconds = 2.0;
    private const double OnsetLevel = 0.01;
    private const double OnsetToleranceSeconds = 0.005;

    // 1-indexed channels as the mapping reads them: deck 1's pads, and the section BEAT ◀ ▶ belong to.
    private const int PadDeck0Channel = 8;
    private const int EchoPadNote = 0x10;
    private const int BeatChannel = 5;
    private const int BeatBackNote = 0x4A;
    private const int BeatForwardNote = 0x4B;

    private readonly string _track = Path.Combine(Path.GetTempPath(), $"burst-{Guid.NewGuid():N}.wav");
    private readonly string _out = Path.Combine(Path.GetTempPath(), $"padlength-{Guid.NewGuid():N}.wav");

    public HeadlessPadEffectLengthTests() => new ToneFixture(ToneHz, TrackSeconds, burstSeconds: BurstSeconds).WriteWav(_track);

    public void Dispose()
    {
        File.Delete(_track);
        File.Delete(_out);
    }

    [Theory]
    [InlineData(BeatForwardNote, 2.0)]
    [InlineData(BeatBackNote, 0.5)]
    public void A_beat_arrow_changes_the_length_of_the_held_echo(int arrowNote, double ratio)
    {
        double before = FirstRepeatSeconds();
        double after = FirstRepeatSeconds(arrowNote);

        Assert.True(Math.Abs(after - before * ratio) <= OnsetToleranceSeconds,
            $"first repeat after {after:F4} s with the arrow, {before:F4} s without; expected a ratio of {ratio}");
    }

    private double FirstRepeatSeconds(int? arrowNote = null)
    {
        var actions = new List<string>
        {
            $"{{ \"action\": \"load\", \"deck\": 1, \"track\": {JsonSerializer.Serialize(_track)}, \"value\": 1.0 }}",
            Note(PadDeck0Channel, EchoPadNote),
        };
        if (arrowNote is { } note) actions.Add(Note(BeatChannel, note));
        actions.Add(FormattableString.Invariant($"{{ \"action\": \"wait\", \"seconds\": {RenderSeconds} }}"));
        var scenario = new ScenarioFactory().Create("{ \"actions\": [ " + string.Join(", ", actions) + " ] }");

        using var session = new HeadlessTestHostFactory().Create().Create().RunScenario(scenario, _out);
        var wav = new RenderedWav(_out);
        int burstStart = NextOnset(wav.Left, 0);
        int repeat = NextOnset(wav.Left, burstStart + (int)(2 * BurstSeconds * wav.SampleRate));
        return (double)(repeat - burstStart) / wav.SampleRate;
    }

    private int NextOnset(float[] samples, int from)
    {
        int at = Array.FindIndex(samples, from, s => Math.Abs(s) > OnsetLevel);
        Assert.True(at >= 0, $"no sound after sample {from}");
        return at;
    }

    private string Note(int channel, int note) =>
        FormattableString.Invariant($"{{ \"action\": \"midi\", \"midiChannel\": {channel}, \"note\": {note} }}");
}
