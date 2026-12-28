using System.Text.Json.Nodes;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>One router case.</summary>
internal sealed class VectorRouter(VectorCase recording, VectorNumbers numbers, CueOutputRouter router, VectorMixSource[] decks,
    int channels)
{
    private readonly VectorCase _recording = recording;
    private readonly VectorNumbers _numbers = numbers;
    private readonly CueOutputRouter _router = router;
    private readonly VectorMixSource[] _decks = decks;
    private readonly int _channels = channels;
    private int _cursor;

    public void Deck(int deck, float masterGain, bool cueActive)
    {
        _decks[deck].MasterGain = masterGain;
        _decks[deck].CueActive = cueActive;
        var step = _recording.Step("set_deck");
        step["deck"] = deck;
        step["masterGain"] = _numbers.Of(masterGain);
        step["cueActive"] = cueActive;
    }

    public void MasterCue(bool on)
    {
        _router.MasterCueActive = on;
        _recording.Step("set_master_cue")["on"] = on;
    }

    public void HeadphoneMix(float? cue, float? master)
    {
        _router.HeadphoneMix = cue is { } c && master is { } m ? new HeadphoneMixGains(c, m) : null;
        var step = _recording.Step("set_headphone_mix");
        step["cue"] = cue is { } a ? _numbers.Of(a) : null;
        step["master"] = master is { } b ? _numbers.Of(b) : null;
    }

    public void Render(int frames)
    {
        var buffer = new float[frames * _channels];
        foreach (var deck in _decks) deck.Peak = null;
        _router.Render(buffer, _channels);

        var step = _recording.Step("render");
        step["frames"] = frames;
        step["inputOffset"] = _cursor;
        step["peaks"] = new JsonArray([.. _decks.Select(d => d.Peak is { } p ? _numbers.Of(p) : null)]);
        step["out"] = _recording.Slice(buffer);
        _cursor += frames * 2;
    }
}
