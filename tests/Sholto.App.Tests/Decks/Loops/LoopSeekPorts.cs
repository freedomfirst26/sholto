using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;


namespace Sholto.App.Tests.Decks.Loops;

/// <summary>The scripted ports with the transport swapped for one that records seeks and the looping swapped for
/// a scripted one.</summary>
internal sealed class LoopSeekPorts(ScriptedPorts inner, ITransportControl transport, IDeckLooping looping) : IDeckPorts
{
    private readonly ScriptedPorts _inner = inner;

    public ITransportControl Transport { get; } = transport;
    public IDeckLooping Looping { get; } = looping;
    public IDeckBeatgrid Beatgrid => _inner.Beatgrid;
    public IDeckTempo Tempo => _inner.Tempo;
    public IDeckMixer Mixer => _inner.Mixer;
    public IDeckEffects Effects => _inner.Effects;
    public IStemControl Stems => _inner.Stems;
    public IDeckVocalEdits VocalEdits => _inner.VocalEdits;
    public ITrackLoading Loading => _inner.Loading;
    public IDeckScratch Scratch => _inner.Scratch;
    public IDeckPlayhead Playhead => _inner.Playhead;
    public IDeckReset Reset => _inner.Reset;
    public IDeckPlayback Playback => _inner.Playback;
}
