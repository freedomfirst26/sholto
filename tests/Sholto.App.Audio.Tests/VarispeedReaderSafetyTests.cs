using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.Tests.Signals;
using Sholto.App.Audio.TimeStretch;
using SoundFlow.Interfaces;

namespace Sholto.App.Audio.Tests;

/// <summary>The varispeed read runs inside the audio callback, where any exception ends the app: whatever speed or
/// position reaches it, it gives back sound or silence.</summary>
public class VarispeedReaderSafetyTests
{
    private const int SampleRate = 48000;
    private const int Frames = 960;
    private const int TrackFrames = 100_000;

    private readonly TestSignals _signals = new();
    private readonly IOptions<VarispeedOptions> _options = Options.Create(new VarispeedOptions());

    public static TheoryData<string> Providers => new() { "scratch", "stems" };

    private ISoundDataProvider Make(string kind)
    {
        var track = _signals.NoiseFrames(TrackFrames, 11, 0.5f);
        if (kind == "scratch") return new ScratchDataProvider(track, SampleRate, _options);
        var silent = new float[track.Length];
        return new StemMixDataProvider(new StemSamples(track, silent, silent, silent), SampleRate,
            Options.Create(new LoopOptions()), _options);
    }

    private static void AssertAudible(ReadOnlySpan<float> samples)
    {
        foreach (float s in samples) Assert.True(Math.Abs(s) < 8f, $"sample {s}");
    }

    [Theory]
    [InlineData(float.NaN, 1.5f, 5000.0)]
    [InlineData(1.5f, float.NaN, 5000.0)]
    [InlineData(float.PositiveInfinity, 1.5f, 5000.0)]
    [InlineData(1.5f, float.NegativeInfinity, 5000.0)]
    [InlineData(1e6f, 1e6f, 5000.0)]
    [InlineData(-3e9f, 1.5f, 5000.0)]
    [InlineData(float.MaxValue, float.MinValue, 5000.0)]
    [InlineData(1.5f, 1.5f, double.NaN)]
    [InlineData(0.5f, 0.5f, double.NaN)]
    [InlineData(-1.5f, -1.5f, double.PositiveInfinity)]
    [InlineData(1.5f, 1.5f, double.NegativeInfinity)]
    [InlineData(-8f, -8f, 1e300)]
    public void A_speed_or_position_it_cannot_read_at_is_silence(float from, float to, double position)
    {
        var reader = new PolyphaseSincReader(new SincKernel(_options), _options);
        var source = new StereoBufferGrainSource(_signals.NoiseFrames(TrackFrames, 12, 0.5f));
        var output = new float[Frames * 2];
        Array.Fill(output, 1f);
        double at = position;

        int read = reader.Read(source, output, Frames, from, to, 0, Frames, ref at, TrackFrames - 2, TrackFrames - 2);

        Assert.Equal(Frames, read);
        Assert.All(output, s => Assert.Equal(0f, s));
        Assert.Equal(position, at);
    }

    [Fact]
    public void Any_bit_pattern_of_speed_and_position_reads_without_throwing()
    {
        var reader = new PolyphaseSincReader(new SincKernel(_options), _options);
        var source = new StereoBufferGrainSource(_signals.NoiseFrames(TrackFrames, 13, 0.5f));
        var output = new float[Frames * 2];
        var random = new Random(14);
        float[] speeds = [0f, 1e-40f, 1.0000001f, 1.024f, 8f, -8f, float.NaN];
        double[] positions = [0, -1, 1e-300, 50_000.5, TrackFrames - 3, int.MaxValue, -int.MaxValue, double.NaN];
        for (int i = 0; i < 20_000; i++)
        {
            float from = random.Next(2) == 0 ? speeds[random.Next(speeds.Length)] : BitConverter.Int32BitsToSingle(random.Next(int.MinValue, int.MaxValue));
            float to = speeds[random.Next(speeds.Length)];
            double at = random.Next(2) == 0 ? positions[random.Next(positions.Length)] : BitConverter.Int64BitsToDouble(random.NextInt64());
            int read = reader.Read(source, output, Frames, from, to, 0, Frames, ref at, TrackFrames - 2, TrackFrames - 2);
            AssertAudible(output.AsSpan(0, read * 2));
        }
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void A_speed_that_is_not_a_number_leaves_the_deck_playing_on_at_its_last_speed(string kind)
    {
        var provider = Make(kind);
        var varispeed = (IVarispeedProvider)provider;
        var buffer = new float[Frames * 2];
        varispeed.SetSpeed(2f);
        provider.ReadBytes(buffer);
        varispeed.SetSpeed(float.NaN);
        Assert.Equal(buffer.Length, provider.ReadBytes(buffer));
        Assert.Equal(Frames * 2 * 2 * 2, provider.Position);
        varispeed.SetSpeed(0.5f);
        Assert.Equal(buffer.Length, provider.ReadBytes(buffer));
        AssertAudible(buffer);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void A_fling_off_the_end_then_normal_speed_is_the_end_of_the_track(string kind)
    {
        var provider = Make(kind);
        var varispeed = (IVarispeedProvider)provider;
        var buffer = new float[Frames * 2];
        // Start so that the last 8x frame lands past the end of the track.
        provider.Seek((TrackFrames - 3 - 8 * 100) * 2);
        varispeed.SetSpeed(8f);
        Assert.InRange(provider.ReadBytes(buffer), 1, buffer.Length - 1);
        provider.ReadBytes(buffer);
        varispeed.SetSpeed(1f);
        provider.ReadBytes(buffer);                     // the ramp back to 1x
        Assert.Equal(0, provider.ReadBytes(buffer));    // steady 1x: this read threw
        Assert.InRange(provider.Position, 0, TrackFrames * 2 + 16);
    }

    [Fact]
    public async Task Two_decks_survive_scratches_pauses_and_stem_handovers_while_playing()
    {
        // One kernel for both decks, as the app shares it; the app thread changes everything while the audio thread reads.
        var kernel = new SincKernel(_options);
        var keyLock = Options.Create(new KeyLockOptions());
        var loops = Options.Create(new LoopOptions());
        var track = _signals.NoiseFrames(TrackFrames, 15, 0.5f);
        var silent = new float[track.Length];
        ScratchDataProvider Raw() => new(track, SampleRate, _options, new KeyLockStretcher(keyLock), keyLock,
            new PolyphaseSincReader(kernel, _options));
        StemMixDataProvider Stems() => new(new StemSamples(track, silent, silent, silent), SampleRate, loops, _options,
            new KeyLockStretcher(keyLock), keyLock, new PolyphaseSincReader(kernel, _options));

        IVarispeedProvider[] current = [Raw(), Raw()];
        HandoverFeed[] feeds = [new((ISoundDataProvider)current[0]), new((ISoundDataProvider)current[1])];
        var paused = new int[2];
        using var stop = new CancellationTokenSource();
        var audio = Task.Factory.StartNew(() =>
        {
            var buffer = new float[Frames * 2];
            long callbacks = 0;
            while (!stop.IsCancellationRequested)
            {
                for (int d = 0; d < 2; d++)
                {
                    if (Volatile.Read(ref paused[d]) != 0) continue;
                    int read = feeds[d].ReadBytes(buffer);
                    AssertAudible(buffer.AsSpan(0, read));
                }
                Volatile.Write(ref callbacks, callbacks + 1);
            }
            return callbacks;
        }, TaskCreationOptions.LongRunning);

        var random = new Random(16);
        for (int i = 0; i < 4_000 && !audio.IsCompleted; i++)
        {
            int d = random.Next(2);
            switch (random.Next(8))
            {
                case 0: current[d].SetSpeed(1.024f); current[d].SetKeyLock(true); break;    // synced, Key lock on
                case 1: feeds[d].Seek(random.Next(TrackFrames) * 2); break;
                case 2: current[d].SetSpeed(1f); break;
                case 3: Volatile.Write(ref paused[d], random.Next(2)); break;
                case 4:
                    var next = Stems();
                    next.SetSpeed(1.024f);
                    feeds[d].HandOverTo(next, now: false);
                    current[d] = next;
                    break;
                default:                                                                     // the platter: vinyl, any speed
                    current[d].SetKeyLock(false);
                    current[d].SetSpeed((float)(random.NextDouble() * 24 - 12));
                    break;
            }
            Thread.Sleep(random.Next(8) == 0 ? 1 : 0);
        }
        stop.Cancel();
        Assert.True(await audio > 0);
    }
}
