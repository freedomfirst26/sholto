using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;


namespace Sholto.App.Tests.Transitions;

/// <summary>A real deck's ports with the loop replaced by a <see cref="SettableLooping"/>.</summary>
internal sealed class LoopablePorts(IDeckPorts inner) : IDeckPorts
{
    private readonly IDeckPorts _inner = inner;

    public SettableLooping SettableLooping { get; } = new();

    public IDeckLooping Looping => SettableLooping;

    public ITransportControl Transport => _inner.Transport;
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
