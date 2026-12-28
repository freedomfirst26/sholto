using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Playback;

namespace Sholto.Interface.Bench.Scripts;

/// <summary>One engine's decks and output bus with no sound card, for the length of one script.</summary>
public interface IScriptRig : IDisposable
{
    IDeckPlayback Deck(int index);

    void SetMasterCue(bool on);

    /// <summary>Null: the headphones MIX knob has not been turned.</summary>
    void SetHeadphoneMix(HeadphoneMixGains? mix);

    /// <summary>The whole device callback for one block: <paramref name="interleaved"/> holds whole frames of
    /// <paramref name="channels"/> samples.</summary>
    void Render(Span<float> interleaved, int channels);
}
