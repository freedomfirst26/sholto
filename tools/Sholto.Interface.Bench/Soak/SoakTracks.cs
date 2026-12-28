using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decoding;
using Sholto.Interface.Bench.Scripts;

namespace Sholto.Interface.Bench.Soak;

/// <inheritdoc cref="ISoakTracks"/>
public sealed class SoakTracks(IScriptSignals signals, IOptions<SoakOptions> options) : ISoakTracks
{
    private readonly IScriptSignals _signals = signals;
    private readonly SoakOptions _options = options.Value;
    private readonly Dictionary<int, SoakDeckTracks> _made = [];

    public SoakDeckTracks For(int deck)
    {
        if (_made.TryGetValue(deck, out var tracks)) return tracks;
        int frames = (int)(_options.TrackSeconds * AudioFileDecoder.TargetSampleRate);
        uint seed = (uint)(deck * 8 + 1);
        tracks = new SoakDeckTracks(
            _signals.Tones(seed, frames, [new ScriptPartial(110, 0.22f), new ScriptPartial(1200, 0.18f)], 0.01f),
            [
                _signals.Clicks(128, frames, 0.4f),
                _signals.Tones(seed + 1, frames, [new ScriptPartial(440, 0.12f)], 0f),
                _signals.Tones(seed + 2, frames, [new ScriptPartial(55, 0.2f)], 0f),
                _signals.Noise(seed + 3, frames, 0.05f),
            ]);
        _made[deck] = tracks;
        return tracks;
    }
}
