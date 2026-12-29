using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.Timing;

namespace Sholto.TestSupport.Decks;

/// <summary>The sound engine itself (the committed library) with no sound card: the decks are its real playbacks, and sound
/// is pulled with <see cref="Render(int,int)"/>. Nothing of the library is touched until <see cref="Start"/>, so decks of an
/// engine never started behave as decks whose output is not there yet. An engine has two decks.</summary>
internal sealed class OfflineEngine : IDeckPlaybackFactory, IDisposable
{
    // The most frames one call into the engine may ask for (see NativeEngineConfigFactory).
    private const int MaxBlockFrames = 4800;

    private readonly NativeEngineSession _session;
    private readonly NativeDeckPlaybackFactory _decks;
    private bool _started;

    /// <summary>Staging that leaves the decks' sound as it is (<see cref="TransparentGain"/>).</summary>
    public OfflineEngine()
        : this(TransparentGain())
    {
    }

    public OfflineEngine(GainStagingOptions gain)
    {
        var log = new RecordingLogFactory().Create("AudioEngine");
        var config = new NativeEngineConfigFactory(
            Options.Create(gain), Options.Create(new VarispeedOptions()), Options.Create(new KeyLockOptions()),
            Options.Create(new LoopOptions()), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()),
            Options.Create(new PadEffectOptions()), Options.Create(new AudioTimingOptions()),
            Options.Create(new MixRecordingOptions()));
        _session = new NativeEngineSession(new NativeEngineApi(), config.Create(), new BufferLoans(), log);
        _decks = new NativeDeckPlaybackFactory(_session, new DeckEffectCatalog(), log);
    }

    /// <summary>No headroom, no look-ahead delay and the highest ceiling the engine takes: a deck at unity reaches the output
    /// sample for sample, as when a test read the deck's own provider.</summary>
    private static GainStagingOptions TransparentGain() =>
        new() { HeadroomDb = 0, LimiterLookaheadMs = 0, LimiterCeilingDb = 24 };

    /// <summary>For a test that puts another part of the engine on it (the recorder, the output).</summary>
    internal NativeEngineSession Session => _session;

    /// <summary>The next deck: each call is one more, whatever number the caller counts.</summary>
    public IDeckPlayback Create(int deckIndex)
    {
        var deck = (NativeDeckPlayback)_decks.Create(_decks.Built.Count);
        if (_started) deck.AnnounceEffects();
        return deck;
    }

    /// <summary>The output is there: decks can load, and their effect chains exist. Does nothing the second time.</summary>
    public void Start()
    {
        _session.Create();
        _started = true;
        foreach (var deck in _decks.Built) deck.AnnounceEffects();
    }

    /// <summary>Plays <paramref name="frames"/> frames and answers them, interleaved.</summary>
    public float[] Render(int frames, int channels = 2)
    {
        var output = new float[frames * channels];
        Render(output.AsSpan(), channels);
        return output;
    }

    /// <summary>Plays into <paramref name="output"/>, filling it.</summary>
    public void Render(Span<float> output, int channels = 2)
    {
        for (int at = 0; at < output.Length; at += MaxBlockFrames * channels)
        {
            var block = output.Slice(at, Math.Min(MaxBlockFrames * channels, output.Length - at));
            var status = _session.Api.Render(_session.Handle, block, channels);
            if (status != NativeMethods.SH_OK)
                throw new InvalidOperationException($"render failed ({status}): {_session.Api.LastError()}");
        }
    }

    public void Dispose() => _session.Destroy();
}
