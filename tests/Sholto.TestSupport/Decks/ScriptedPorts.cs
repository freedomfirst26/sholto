using Sholto.App.Audio.Playback;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;

namespace Sholto.TestSupport.Decks;

/// <summary>A real deck's ports with the transport, loading and playhead replaced by ones the test
/// controls, so a session can be driven (play, position, load) with no audio behind it.</summary>
internal sealed class ScriptedPorts : IDeckPorts
{
    private readonly IDeckPorts _inner;

    /// <param name="inner">The real deck's ports the rest is taken from.</param>
    /// <param name="analysisProvider">Replaces the deck's analysis provider, or null to keep the real one.</param>
    /// <param name="effects">Replaces the deck's effects (a real deck's echo does nothing until an audio engine is attached), or null.</param>
    /// <param name="stems">Replaces the deck's stem control, to see what reaches the audio, or null.</param>
    /// <param name="looping">Replaces the deck's loops (a real deck loops only with stems loaded), or null.</param>
    public ScriptedPorts(IDeckPorts inner, IAnalysisProvider? analysisProvider = null, IDeckEffects? effects = null, IStemControl? stems = null,
        IDeckLooping? looping = null)
    {
        _inner = inner;
        Looping = looping ?? inner.Looping;
        Effects = effects ?? inner.Effects;
        Stems = stems ?? inner.Stems;
        ScriptedLoading = new ScriptedLoading(inner.Loading, analysisProvider);
        Spy = new SpyTransport(ScriptedLoading);
    }

    public ScriptedLoading ScriptedLoading { get; }

    public SpyTransport Spy { get; }

    public ScriptedPlayhead ScriptedPlayhead { get; } = new();

    public ITransportControl Transport => Spy;
    public ITrackLoading Loading => ScriptedLoading;
    public IDeckPlayhead Playhead => ScriptedPlayhead;

    public IDeckLooping Looping { get; }
    public IDeckBeatgrid Beatgrid => _inner.Beatgrid;
    public IDeckTempo Tempo => _inner.Tempo;
    public IDeckMixer Mixer => _inner.Mixer;
    public IDeckEffects Effects { get; }
    public IStemControl Stems { get; }
    public IDeckVocalEdits VocalEdits => _inner.VocalEdits;
    public IDeckScratch Scratch => _inner.Scratch;
    public IDeckReset Reset => _inner.Reset;
    public IDeckPlayback Playback => _inner.Playback;
}
