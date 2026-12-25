using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Output;
using System.Diagnostics;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Stems;
using Sholto.Data.Decks;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.Rendering;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>The load-stall scenario over the real decks, router, decoder, stem decoder and GC latency policy, composed as
/// Bench composes them. Deck 2's loads run as the app runs them: the decode on a worker, the deck swap on the calling
/// ("app") thread, the stems decoded and balanced on workers and then switched in on the calling thread.</summary>
public sealed class LoadStallProbe(
    IBenchDeck benchDeck,
    IAudioFileDecoder decoder,
    IStemDecoder stemDecoder,
    IStemMixtureBalancer balancer,
    ICueOutputRouterFactory routers,
    IPlayingDecksGcLatencyFactory gcLatencies,
    IPacedAudioThreadFactory audioThreads,
    IGcMeter gc,
    IBufferPool<float> samplePool,
    IOptions<LoadStallOptions> options) : ILoadStallProbe
{
    private readonly IBenchDeck _benchDeck = benchDeck;
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IStemDecoder _stemDecoder = stemDecoder;
    private readonly IStemMixtureBalancer _balancer = balancer;
    private readonly ICueOutputRouterFactory _routers = routers;
    private readonly IPlayingDecksGcLatencyFactory _gcLatencies = gcLatencies;
    private readonly IPacedAudioThreadFactory _audioThreads = audioThreads;
    private readonly IGcMeter _gc = gc;
    private readonly IBufferPool<float> _samplePool = samplePool;
    private readonly LoadStallOptions _options = options.Value;
    private readonly AudioFormat _format = new()
    {
        SampleRate = AudioFileDecoder.TargetSampleRate, Channels = AudioFileDecoder.TargetChannels, Format = SampleFormat.F32,
    };

    /// <inheritdoc/>
    public LoadStallReport Run(LoadStallFixture fixture, bool gcPolicyOff) => WithTwoDecks((output, deck1, deck2) =>
    {
        var gcLatency = _gcLatencies.Create(gcPolicyOff);
        try
        {
            deck1.Load(fixture.PlayingTrack, _decoder.Decode(fixture.PlayingTrack), AudioFileDecoder.TargetSampleRate);
            deck1.Play();
            gcLatency.Handle(new DeckPlayStateChanged(1, PlayPhase.Playing, false));

            // Start from a settled heap, so what follows is the loads' own cost.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var samples = new List<LoadStallSample>();
            long audioAllocated;
            using (var audio = output.CreatePacedThread(_audioThreads, _format.Channels, _options.FramesPerCallback, _format.SampleRate))
            {
                audio.Start();
                Thread.Sleep(_options.SettleTime);
                long audioAllocatedBefore = audio.AllocatedBytes;
                int total = _options.WarmupLoads + _options.Loads;
                for (int i = 1; i <= total; i++)
                {
                    var before = _gc.Take();
                    var clock = Stopwatch.StartNew();
                    LoadWithStems(deck2, fixture);
                    double loadMs = clock.Elapsed.TotalMilliseconds;
                    Thread.Sleep(_options.SettleTime);
                    // Once the engine has had time to take the load: an engine with an event queue hands the replaced
                    // track's arrays back here, as the app's frame tick does, so the next load can reuse them.
                    output.Tick();
                    var after = _gc.Take();
                    samples.Add(new LoadStallSample(i, i <= _options.WarmupLoads, loadMs, (after.TotalPause - before.TotalPause).TotalMilliseconds,
                        after.Gen0 - before.Gen0, after.Gen1 - before.Gen1, after.Gen2 - before.Gen2,
                        (after.AllocatedBytes - before.AllocatedBytes) / (1024.0 * 1024.0)));
                }
                audio.Stop();
                audioAllocated = audio.AllocatedBytes - audioAllocatedBefore;
            }

            return new LoadStallReport(output.TimingSummary()
                ?? throw new InvalidOperationException("audio timing is switched off; the load-stall scenario needs it"), samples,
                audioAllocated);
        }
        finally
        {
            gcLatency.Handle(new DeckPlayStateChanged(1, PlayPhase.Stopped, false));
        }
    });

    /// <inheritdoc/>
    public float[] RenderPlayingDeck(LoadStallFixture fixture, bool withLoads) => WithTwoDecks((output, deck1, deck2) =>
    {
        deck1.Load(fixture.PlayingTrack, _decoder.Decode(fixture.PlayingTrack), AudioFileDecoder.TargetSampleRate);
        deck1.Play();

        int channels = _format.Channels;
        int frames = _options.FramesPerCallback;
        int buffersPerLoad = Math.Max(1, (int)(_options.SettleTime.TotalSeconds * _format.SampleRate / frames));
        int loads = _options.WarmupLoads + _options.Loads;
        var rendered = new float[(loads + 1) * buffersPerLoad * frames * channels];
        int at = 0;
        for (int block = 0; block <= loads; block++)
        {
            if (block > 0 && withLoads) LoadWithStems(deck2, fixture);
            for (int b = 0; b < buffersPerLoad; b++)
            {
                output.Render(rendered.AsSpan(at, frames * channels), channels);
                at += frames * channels;
            }
        }
        return rendered;
    });

    /// <inheritdoc/>
    public float[] RenderLoadedDeck(LoadStallFixture fixture, bool switchToStems)
    {
        using var engine = _benchDeck.CreateEngine();
        var deck = _benchDeck.Create(engine);
        try
        {
            var bus = engine.CreateOutput(_format, [deck], _routers);
            var track = _decoder.DecodeInto(fixture.LoadedTrack, _samplePool);
            track.Samples.Retain();
            deck.Load(fixture.LoadedTrack, track);
            deck.Play();

            int channels = _format.Channels;
            int frames = _options.FramesPerCallback;
            int buffers = Math.Max(2, (int)(_options.SettleTime.TotalSeconds * _format.SampleRate / frames));
            var output = new float[2 * buffers * frames * channels];
            int at = 0;
            for (int block = 0; block < 2; block++)
            {
                if (block == 1 && switchToStems)
                {
                    var stems = _stemDecoder.DecodeAsync(fixture.Stems).GetAwaiter().GetResult();
                    _balancer.Balance(stems, track.Samples.Span);
                    deck.Loading.SwitchToStemMode(deck.Loading.BuildStemProvider(stems), stems);
                }
                for (int b = 0; b < buffers; b++)
                {
                    bus.Render(output.AsSpan(at, frames * channels), channels);
                    at += frames * channels;
                }
            }
            track.Samples.Release();
            return output;
        }
        finally
        {
            deck.Unload();
        }
    }

    private T WithTwoDecks<T>(Func<IBenchOutput, Deck, Deck, T> run)
    {
        using var engine = _benchDeck.CreateEngine();
        var deck1 = _benchDeck.Create(engine);
        var deck2 = _benchDeck.Create(engine);
        try
        {
            return run(engine.CreateOutput(_format, [deck1, deck2], _routers), deck1, deck2);
        }
        finally
        {
            try { deck1.Unload(); }
            finally { deck2.Unload(); }
        }
    }

    private void LoadWithStems(Deck deck, LoadStallFixture fixture)
    {
        // As TrackLoader: decode on a worker into the shared pool, then load on the app thread (the deck takes the reference).
        var track = Task.Run(() => _decoder.DecodeInto(fixture.LoadedTrack, _samplePool)).GetAwaiter().GetResult();
        track.Samples.Retain(); // the balance below reads it after the deck owns it, as the analysis run does
        deck.Load(fixture.LoadedTrack, track);
        // As TrackAnalysisRun: decode the stems, balance them against the track and build the provider on workers, then
        // hand it over on the app thread.
        var (stems, provider) = Task.Run(async () =>
        {
            var decoded = await _stemDecoder.DecodeAsync(fixture.Stems);
            _balancer.Balance(decoded, track.Samples.Span);
            return (decoded, deck.Loading.BuildStemProvider(decoded));
        }).GetAwaiter().GetResult();
        track.Samples.Release();
        deck.Loading.SwitchToStemMode(provider, stems);
    }
}
