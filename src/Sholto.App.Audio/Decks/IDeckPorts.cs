using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;

namespace Sholto.App.Audio.Decks;

/// <summary>The role-scoped ports of one deck, handed to consumers in place of the whole <see cref="Deck"/>.</summary>
public interface IDeckPorts
{
    ITransportControl Transport { get; }
    IDeckLooping Looping { get; }
    IDeckBeatgrid Beatgrid { get; }
    IDeckTempo Tempo { get; }
    IDeckMixer Mixer { get; }
    IDeckEffects Effects { get; }
    IStemControl Stems { get; }
    IDeckVocalEdits VocalEdits { get; }
    ITrackLoading Loading { get; }
    IDeckScratch Scratch { get; }
    IDeckPlayhead Playhead { get; }
    IDeckReset Reset { get; }
    IDeckPlayback Playback { get; }
}
