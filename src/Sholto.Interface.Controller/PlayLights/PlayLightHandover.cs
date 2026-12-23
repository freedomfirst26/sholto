using Microsoft.Extensions.Options;

namespace Sholto.Interface.Controller.PlayLights;

/// <summary>A playing deck runs its chase, except one that has been heard in the main mix, is now faded out, and
/// has the other deck playing and heard. A deck not yet heard (being cued) runs it. An unmeasured fader plays at
/// unity, so it counts as heard. Stopping forgets that the deck was heard.</summary>
public sealed class PlayLightHandover(IOptions<PlayLightChaseOptions> options) : IPlayLightHandover
{
    private const int Decks = 2;

    private readonly double _audibleGain = options.Value.AudibleGain;
    private readonly bool[] _playing = new bool[Decks];
    private readonly bool[] _known = new bool[Decks];
    private readonly double[] _gain = new double[Decks];
    private readonly bool[] _heard = new bool[Decks];

    public void SetPlaying(int deck, bool playing)
    {
        _playing[deck] = playing;
        if (!playing) _heard[deck] = false;
        Remember(deck);
    }

    public void SetGain(int deck, bool known, double gain)
    {
        _known[deck] = known;
        _gain[deck] = gain;
        Remember(deck);
    }

    public bool Runs(int deck)
    {
        var other = 1 - deck;
        return _playing[deck] && !(_heard[deck] && !Audible(deck) && _playing[other] && Audible(other));
    }

    private bool Audible(int deck) => !_known[deck] || _gain[deck] >= _audibleGain;

    private void Remember(int deck)
    {
        if (_playing[deck] && Audible(deck)) _heard[deck] = true;
    }
}
