using Sholto.App.Audio.Playback;
using Sholto.TestSupport.Decks;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stems;
using Xunit;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tests;

/// <summary>Halving a loop stops at <see cref="LoopOptions.MinBeats"/> and never lets the playhead out, on the real
/// loop logic (<see cref="DeckLooping"/>) and a deck of the sound engine, rendered buffer by buffer as the audio
/// callback does.</summary>
public class LoopMinimumLengthTests : IDisposable
{
    private const int Rate = 48000;
    private const double TrackSeconds = 30;
    private const int BufferFrames = 512;
    private const int Halvings = 20;
    private const int WrapsPerHalving = 10;
    private const long TrackSamples = (long)(TrackSeconds * Rate) * 2;

    private readonly OfflineEngine _engine = new();
    private readonly SpyDeckPlayback _playback;
    private readonly TrackAnalysis _analysis = new();
    private readonly List<LoopRegion?> _changes = [];
    private readonly float[] _buffer = new float[BufferFrames * 2];

    public LoopMinimumLengthTests()
    {
        var rng = new Random(7);
        float[] Stem()
        {
            var s = new float[TrackSamples];
            for (int i = 0; i < s.Length; i++) s[i] = (float)(rng.NextDouble() - 0.5) * 0.25f;
            return s;
        }
        _engine.Start();
        _playback = new SpyDeckPlayback(_engine.Create(0));
        var stems = new StemSamples(Stem(), Stem(), Stem(), Stem());
        _playback.SwitchToStems(_playback.PrepareStems(stems), stems);
    }

    public void Dispose() => _engine.Dispose();

    public static TheoryData<double, float, bool> Matrix()
    {
        var data = new TheoryData<double, float, bool>();
        foreach (var bpm in new[] { 80.0, 128.0, 174.0 })
            foreach (var speed in new[] { 0.94f, 1f, 1.06f })
                foreach (var keyLock in new[] { true, false })
                    data.Add(bpm, speed, keyLock);
        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void Halving_a_four_beat_loop_twenty_times_never_breaks_out_and_stops_at_a_thirty_second(
        double bpm, float speed, bool keyLock)
    {
        var looping = Make(bpm);
        _playback.SetKeyLock(keyLock);
        _playback.SetSpeed(speed);
        _playback.Seek(TimeSpan.FromSeconds(10));
        _playback.Play();
        looping.EnableBeatLoopBeats(4);
        var four = Assert.NotNull(looping.ActiveLoop);
        double expectedBeats = 4;
        long expectedLength = four.LengthSamples;

        for (int i = 0; i < Halvings; i++)
        {
            RenderUntilPastTheNextLoopOut(looping);
            looping.HalveLoop();
            if (expectedBeats > 1 / 32.0)
            {
                expectedBeats /= 2;
                expectedLength = expectedLength / 2 & ~1L;
            }

            Assert.Equal(expectedBeats, looping.ActiveLoopBeats);
            Assert.Equal(new LoopRegion(four.StartSample, four.StartSample + expectedLength), looping.ActiveLoop);
            AssertStaysInside(looping, $"halve {i + 1}");
        }

        Assert.Equal(1 / 32.0, looping.ActiveLoopBeats);
    }

    [Fact]
    public void Halving_at_the_floor_changes_and_announces_nothing()
    {
        var looping = Make(120);
        looping.EnableBeatLoopBeats(1 / 32.0);
        var floor = looping.ActiveLoop;
        _changes.Clear();

        looping.HalveLoop();

        Assert.Equal(floor, looping.ActiveLoop);
        Assert.Equal(floor, _playback.ActiveLoop);
        Assert.Empty(_changes);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(128)]
    [InlineData(174)]
    public void Halving_to_the_floor_and_doubling_back_loses_only_the_whole_frames_the_halving_dropped(double bpm)
    {
        var looping = Make(bpm);
        looping.EnableBeatLoopBeats(4);
        var four = Assert.NotNull(looping.ActiveLoop);
        long floorFrames = four.LengthSamples / 2 / 128;   // 4 beats to 1/32: seven halvings

        for (int i = 0; i < Halvings; i++) looping.HalveLoop();
        for (int i = 0; i < 7; i++) looping.DoubleLoop();

        Assert.Equal(4, looping.ActiveLoopBeats);
        Assert.Equal(new LoopRegion(four.StartSample, four.StartSample + floorFrames * 128 * 2), looping.ActiveLoop);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(128)]
    [InlineData(174)]
    public void A_hand_made_loop_of_unknown_beats_takes_its_floor_from_the_tempo(double bpm)
    {
        var looping = Make(bpm);
        looping.EngageLoop(10.0, 10.0 + 60.0 / bpm, null);   // one beat long, but nobody said so
        long oneBeat = Assert.NotNull(looping.ActiveLoop).LengthSamples;

        for (int i = 0; i < Halvings; i++) looping.HalveLoop();

        Assert.Equal(oneBeat / 2 / 32 * 2, Assert.NotNull(looping.ActiveLoop).LengthSamples);
        Assert.Null(looping.ActiveLoopBeats);
    }

    [Fact]
    public void With_no_tempo_a_loop_halves_down_to_ten_milliseconds()
    {
        var looping = Make(bpm: null);
        looping.EngageLoop(10.0, 10.16, null);

        for (int i = 0; i < Halvings; i++) looping.HalveLoop();

        Assert.Equal(480 * 2, Assert.NotNull(looping.ActiveLoop).LengthSamples);   // 160 ms halved four times
    }

    [Fact]
    public void A_hand_made_loop_already_under_the_floor_is_left_as_it_is()
    {
        var looping = Make(120);
        looping.EngageLoop(10.0, 10.010, null);   // LOOP OUT's own 10 ms minimum; 1/32 beat is 15.6 ms
        var made = Assert.NotNull(looping.ActiveLoop);

        looping.HalveLoop();

        Assert.Equal(made, looping.ActiveLoop);
    }

    [Fact]
    public void A_pad_shorter_than_the_floor_leaves_the_loop_running_at_the_floor()
    {
        var looping = Make(120);
        looping.ResizeOrToggleBeatLoopBeats(4);

        looping.ResizeOrToggleBeatLoopBeats(1 / 64.0);

        Assert.Equal(1 / 32.0, looping.ActiveLoopBeats);
        Assert.NotNull(_playback.ActiveLoop);
    }

    [Fact]
    public void The_floor_is_the_option()
    {
        var looping = Make(120, new LoopOptions { MinBeats = 0.25 });
        looping.EnableBeatLoopBeats(4);

        for (int i = 0; i < Halvings; i++) looping.HalveLoop();

        Assert.Equal(0.25, looping.ActiveLoopBeats);
    }

    private DeckLooping Make(double? bpm, LoopOptions? options = null)
    {
        if (bpm is { } tempo)
        {
            double beat = 60.0 / tempo;
            var beats = Enumerable.Range(0, (int)(TrackSeconds / beat)).Select(i => i * beat).ToArray();
            _analysis.Set(new BasicAnalysis(null!, tempo, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        }
        var looping = new DeckLooping(_playback, () => _analysis, () => _playback.PositionSamples / 2, () => TrackSamples / 2,
            Options.Create(options ?? new LoopOptions()), new RecordingLogFactory().Create("Deck"));
        looping.LoopChanged += _changes.Add;
        return looping;
    }

    /// <summary>Plays on until the playhead is in the loop's second half, so a halve now lands behind it.</summary>
    private void RenderUntilPastTheNextLoopOut(DeckLooping looping)
    {
        var loop = Assert.NotNull(looping.ActiveLoop);
        long half = loop.StartSample + loop.LengthSamples / 2;
        int limit = (int)(TrackSamples / _buffer.Length);
        for (int i = 0; i < limit; i++)
        {
            _engine.Render(_buffer);
            if (_playback.PositionSamples >= half && _playback.PositionSamples < loop.EndSample) return;
        }
        Assert.Fail("the playhead never reached the loop's second half");
    }

    private void AssertStaysInside(DeckLooping looping, string when)
    {
        var loop = Assert.NotNull(looping.ActiveLoop);
        Assert.Equal(loop, _playback.ActiveLoop);
        long buffers = WrapsPerHalving * loop.LengthSamples / _buffer.Length + WrapsPerHalving;
        for (long i = 0; i < buffers; i++)
        {
            _engine.Render(_buffer);
            Assert.True(_playback.IsPlaying, $"{when}: the deck stopped");
            long pos = _playback.PositionSamples;
            if (pos < loop.StartSample || pos >= loop.EndSample)
                Assert.Fail($"{when}: playhead {pos} outside loop {loop.StartSample} → {loop.EndSample} after {i + 1} buffers");
        }
    }
}
