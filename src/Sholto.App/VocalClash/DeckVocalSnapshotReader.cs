using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decoding;
using Sholto.App.Decks;
using Sholto.Data.VocalClash;

namespace Sholto.App.VocalClash;

/// <summary>See <see cref="IDeckVocalSnapshotReader"/>. A deck's vocals are audible when its channel gain is at least
/// <see cref="VocalClashOptions.AudibleGain"/> (unmeasured gain plays at unity) and, on a deck playing stems, its vocal
/// stem is on and at least <see cref="VocalClashOptions.AudibleVocalLevel"/>. A deck without stems plays the full mix,
/// so its vocal-stem switch and level do not silence its vocals.</summary>
public sealed class DeckVocalSnapshotReader(IOptions<VocalClashOptions> options) : IDeckVocalSnapshotReader
{
    // Loop bounds are interleaved stereo samples.
    private const double SamplesPerSecond = 2.0 * AudioFileDecoder.TargetSampleRate;

    private readonly VocalClashOptions _options = options.Value;

    public DeckVocalSnapshot Read(IDeckSession deck)
    {
        var loop = deck.Looping.ActiveLoop;
        double? loopStart = loop is { } l ? l.StartSample / SamplesPerSecond : null;
        double? loopEnd = loop is { } l2 ? l2.EndSample / SamplesPerSecond : null;
        var gain = deck.GainKnown ? deck.EffectiveGain : 1.0;
        var vocalStemOff = deck.HasStems && (!deck.VocalsActive || deck.VocalsLevel < _options.AudibleVocalLevel);
        var audible = !vocalStemOff && gain >= _options.AudibleGain;
        return new DeckVocalSnapshot(
            deck.PlaybackSeconds, deck.Tempo.PlaybackSpeed, deck.LoadedTrack?.Duration.TotalSeconds ?? 0,
            loopStart, loopEnd, deck.Analysis.Get<IReadOnlyList<VocalRegion>>(), audible,
            deck.IsPlaying, deck.IsScrubbing || deck.IsScratching, deck.EffectiveBpm);
    }
}
