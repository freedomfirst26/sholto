using Sholto.Data.Decks;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.PlayLights;

/// <summary>Sits between the LED adapter and the surface for the BEAT SYNC, loop IN and loop OUT lights: it is
/// told what each would show on its own and writes either that or the chase.</summary>
public interface IPlayLightChase : ILoopLightSink
{
    /// <summary>What BEAT SYNC shows when no chase runs.</summary>
    void SetBeatSyncLight(int deck, bool on);

    /// <summary><paramref name="ending"/>: the track is near its end, and BEAT SYNC keeps its end-of-track
    /// flash.</summary>
    void SetPlaying(int deck, bool playing, bool ending);

    /// <summary>A running loop owns IN and OUT.</summary>
    void SetLoopActive(int deck, bool active);

    /// <summary>A pending or adjusted loop edge owns IN and OUT.</summary>
    void SetLoopEditing(int deck, bool editing);

    void SetSections(in DeckSectionsChanged sections);

    /// <summary>The playhead moved.</summary>
    void SetPosition(int deck, double seconds);

    /// <summary>A fader or the crossfader moved.</summary>
    void SetMix(in DeckMixChanged mix);
}
