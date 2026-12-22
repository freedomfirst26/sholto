using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>The auto gain one deck is playing its track at. State, one slot per deck.</summary>
/// <param name="Deck">0 for deck 1, 1 for deck 2.</param>
/// <param name="Applied">True when auto gain is on and the track's loudness is known, so <paramref name="GainDb"/> is
/// in force; false with no track, before the loudness is measured, for a silent track, or with auto gain off.</param>
/// <param name="GainDb">The levelling applied under TRIM, in dB (negative turns a loud master down); 0 when not
/// applied.</param>
/// <param name="LoudnessLufs">The track's measured integrated loudness, in LUFS; null until it is known.</param>
public readonly record struct DeckAutoGainChanged(int Deck, bool Applied, double GainDb, double? LoudnessLufs) : IStateEvent
{
    public int Slot => Deck;
}
