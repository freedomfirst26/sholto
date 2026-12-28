using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Tests.Headphones;
using Sholto.App.Audio.Timing;
using Sholto.TestSupport.Decks;
using SoundFlow.Backends.MiniAudio;
using SfMixer = SoundFlow.Components.Mixer;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests.GainStaging;

/// <summary>The live output path with no device: real decks (<see cref="TestDeckFactory"/> with the app's chain, TRIM first),
/// the router from the real factory at the app's <see cref="GainStagingOptions"/>, under a master mixer set up as
/// <see cref="AudioEngine.Start(string)"/> sets up the device's. <see cref="Live"/> pulls a buffer exactly as the miniaudio
/// callback does (clear, then MasterMixer.Process); <see cref="Bench"/> pulls the router directly, as Bench's offline renderer does.</summary>
internal sealed class LivePathRig : IDisposable
{
    public const int Rate = 48000;

    private readonly MiniAudioEngine _engine = new();
    private readonly AudioFormat _stereo = new() { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };
    private readonly ICueOutputRouterFactory _routers;
    private readonly List<Deck> _decks = [];

    public LivePathRig(GainStagingOptions? staging = null)
    {
        _routers = new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(staging ?? new GainStagingOptions()));
    }

    /// <summary>A playing deck, fader up, loaded with <paramref name="seconds"/> of a sine at <paramref name="dbfs"/> on both channels.</summary>
    public Deck Deck(double frequency, double dbfs, double seconds = 4)
    {
        var deck = (Deck)new TestDeckFactory(new PlaybackProviderFactoryBuilder().Build(), liveChain: true)
            .Create().Tempo;
        deck.AttachEngine(_engine, _stereo);
        double amplitude = Math.Pow(10, dbfs / 20);
        int frames = (int)(seconds * Rate);
        var samples = new float[frames * 2];
        for (int f = 0; f < frames; f++)
            samples[f * 2] = samples[f * 2 + 1] = (float)(amplitude * Math.Sin(2 * Math.PI * frequency * f / Rate));
        deck.Load("gain-staging-tone.wav", samples, Rate);
        deck.Volume = 1f;
        deck.Play();
        _decks.Add(deck);
        return deck;
    }

    /// <summary>The device-side graph for these decks: a master mixer at unity holding the router.</summary>
    public (SfMixer Master, CueOutputRouter Router) Device(int channels, bool masterCue = false, HeadphoneMixGains? mix = null)
    {
        var format = new AudioFormat { SampleRate = Rate, Channels = channels, Format = SampleFormat.F32 };
        var router = _routers.Create(_engine, format, [.. _decks.Select(d => d.EngineDeck())], masterCue, new NullMasterTap(), mix);
        var master = new SfMixer(_engine, format, isMasterMixer: true);
        master.UseUnityGain();
        master.AddComponent(router);
        return (master, router);
    }

    /// <summary>Renders <paramref name="frames"/> frames in device-sized buffers through the live graph.</summary>
    public float[] Live(SfMixer master, int channels, int frames, int period = 960)
    {
        var output = new float[frames * channels];
        for (int done = 0; done < frames; done += period)
        {
            var span = output.AsSpan(done * channels, Math.Min(period, frames - done) * channels);
            span.Clear();
            master.Process(span, channels);
        }
        return output;
    }

    /// <summary>Renders through the router alone, as Bench's OfflineRenderer does.</summary>
    public float[] Bench(CueOutputRouter router, int channels, int frames, int period = 960)
    {
        var output = new float[frames * channels];
        for (int done = 0; done < frames; done += period)
        {
            var span = output.AsSpan(done * channels, Math.Min(period, frames - done) * channels);
            span.Clear();
            router.Process(span, channels);
        }
        return output;
    }

    /// <summary>Level of <paramref name="frequency"/> in <paramref name="channel"/> over the last <paramref name="frames"/> frames, dBFS.</summary>
    public double Dbfs(float[] buffer, int channels, int channel, double frequency, int frames)
    {
        var tail = buffer.AsSpan(buffer.Length - frames * channels).ToArray();
        var level = new ToneLevel();
        return level.Dbfs(level.Amplitude(tail, channels, channel, frequency, Rate));
    }

    public void Dispose()
    {
        foreach (var deck in _decks) deck.Unload();
        _engine.Dispose();
    }
}
