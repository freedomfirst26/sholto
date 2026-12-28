using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stems;
using Xunit;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tests;

/// <summary>Bug 2026-12-20 (desk): a 4-bar beat-snap loop at 175 BPM, halved three times, let playback run on past
/// loop-out. Replayed here on the real loop logic (<see cref="DeckLooping"/>) and the real stem-mix provider the
/// deck plays through, rendered buffer by buffer as the audio callback does, across Key lock on/off and tempo
/// 0.98/1.0. After the last halving the playhead must stay inside [loop-in, loop-out) for ten seconds.</summary>
public class LoopHoldsPlayheadMatrixTests
{
    private const int Rate = 48000;
    private const double Bpm = 175;
    private const double FirstBeatSec = 0.05;
    private const double TrackSeconds = 30;
    private const int BufferFrames = 512;
    private const double RenderSeconds = 10;

    private readonly StemMixDataProvider _stems;
    private readonly TrackAnalysis _analysis = new();
    private readonly DeckLooping _looping;
    private readonly float[] _buffer = new float[BufferFrames * 2];

    public LoopHoldsPlayheadMatrixTests()
    {
        int samples = (int)(TrackSeconds * Rate) * 2;
        var rng = new Random(7);
        float[] Stem()
        {
            var s = new float[samples];
            for (int i = 0; i < s.Length; i++) s[i] = (float)(rng.NextDouble() - 0.5) * 0.25f;
            return s;
        }
        _stems = new StemMixDataProvider(new StemSamples(Stem(), Stem(), Stem(), Stem()), Rate,
            Options.Create(new LoopOptions()));
        double beat = 60.0 / Bpm;
        var beats = Enumerable.Range(0, (int)((TrackSeconds - FirstBeatSec) / beat)).Select(i => FirstBeatSec + i * beat).ToArray();
        _analysis.Set(new BasicAnalysis(null!, Bpm, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        _looping = new DeckLooping(new RecordingDeckPlayback(() => _stems), () => _analysis, () => _stems.Position / 2, () => samples / 2,
            Options.Create(new LoopOptions()), new RecordingLogFactory().Create("Deck"));
    }

    [Theory]
    [InlineData(true, 0.98f)]
    [InlineData(false, 0.98f)]
    [InlineData(true, 1.0f)]
    [InlineData(false, 1.0f)]
    public void Halving_a_loop_three_times_keeps_the_playhead_inside_it(bool keyLock, float speed)
    {
        StartAt(10.0, keyLock, speed);   // just after a downbeat: beat-snap puts loop-in behind the playhead
        _looping.EnableBeatLoop(4);
        for (int i = 0; i < 3; i++)
        {
            Render(0.3);                 // a DJ's quick presses of ½×
            _looping.HalveLoop();
        }

        AssertStaysInsideLoop();
    }

    [Theory]
    [InlineData(true, 0.98f)]
    [InlineData(false, 0.98f)]
    [InlineData(true, 1.0f)]
    [InlineData(false, 1.0f)]
    public void A_four_bar_loop_keeps_the_playhead_inside_it(bool keyLock, float speed)
    {
        StartAt(10.0, keyLock, speed);
        _looping.EnableBeatLoop(4);

        AssertStaysInsideLoop();
    }

    [Theory]
    [InlineData(true, 0.98f)]
    [InlineData(false, 0.98f)]
    [InlineData(true, 1.0f)]
    [InlineData(false, 1.0f)]
    public void Halving_while_still_inside_the_new_length_keeps_the_playhead_inside_it(bool keyLock, float speed)
    {
        StartAt(9.95, keyLock, speed);   // a little before the downbeat: loop engages on arrival
        _looping.EnableBeatLoop(4);
        _looping.HalveLoop();
        _looping.HalveLoop();
        _looping.HalveLoop();

        AssertStaysInsideLoop();
    }

    [Theory]
    [InlineData(true, 0.98f)]
    [InlineData(false, 0.98f)]
    [InlineData(true, 1.0f)]
    [InlineData(false, 1.0f)]
    public void A_seek_past_loop_out_is_carried_back_into_the_loop(bool keyLock, float speed)
    {
        // As the magnet's phase snap did on the desk: a relative seek of up to half a bar from inside a half-bar loop.
        StartAt(10.0, keyLock, speed);
        _looping.EnableBeatLoop(4);
        _looping.HalveLoop();
        _looping.HalveLoop();
        _looping.HalveLoop();
        Render(0.2);
        _stems.Seek((int)(_looping.ActiveLoop!.Value.EndSample + Rate / 4 * 2));

        AssertStaysInsideLoop();
    }

    [Fact]
    public void Halving_past_the_new_loop_out_keeps_the_phase_within_the_loop()
    {
        StartAt(10.0, keyLock: false, speed: 1f);
        _looping.EnableBeatLoop(4);
        var four = _looping.ActiveLoop!.Value;
        Render(1.0);
        long before = _stems.Position;

        _looping.HalveLoop();
        _looping.HalveLoop();
        _looping.HalveLoop();
        Render((double)BufferFrames / Rate);

        var loop = _looping.ActiveLoop!.Value;
        long expected = loop.StartSample + (before + BufferFrames * 2 - four.StartSample) % loop.LengthSamples;
        Assert.Equal(expected, _stems.Position);
    }

    private void StartAt(double seconds, bool keyLock, float speed)
    {
        _stems.SetKeyLock(keyLock);
        _stems.SetSpeed(speed);
        _stems.Seek((int)(seconds * Rate) * 2);
        _stems.ReadBytes(_buffer);   // apply the seek, as the audio callback does
    }

    private void Render(double seconds)
    {
        int buffers = (int)Math.Ceiling(seconds * Rate / BufferFrames);
        for (int i = 0; i < buffers; i++) _stems.ReadBytes(_buffer);
    }

    private void AssertStaysInsideLoop()
    {
        var loop = Assert.NotNull(_looping.ActiveLoop);
        int buffers = (int)(RenderSeconds * Rate / BufferFrames);
        bool entered = false;
        for (int i = 0; i < buffers; i++)
        {
            Assert.Equal(_buffer.Length, _stems.ReadBytes(_buffer));
            long pos = _stems.Position;
            bool inside = pos >= loop.StartSample && pos < loop.EndSample;
            if (inside) entered = true;
            else if (entered || pos >= loop.EndSample)
                Assert.Fail($"playhead {pos / 2.0 / Rate:F3} s outside loop {loop.StartSample / 2.0 / Rate:F3} s → " +
                            $"{loop.EndSample / 2.0 / Rate:F3} s after {(i + 1) * BufferFrames / (double)Rate:F3} s");
        }
        Assert.True(entered, "playhead never reached the loop");
    }
}
