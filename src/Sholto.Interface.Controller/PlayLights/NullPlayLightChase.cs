using Sholto.Data.Decks;

namespace Sholto.Interface.Controller.PlayLights;

/// <summary>No chase: every value goes straight to the surface.</summary>
public sealed class NullPlayLightChase(IControlSurface surface) : IPlayLightChase
{
    private readonly IControlSurface _surface = surface;

    public void SetBeatSyncLight(int deck, bool on) => _surface.SetBeatSyncLight(deck, on);

    public void SetLoopLights(int deck, bool inOn, bool outOn) => _surface.SetLoopLights(deck, inOn, outOn);

    public void SetPlaying(int deck, bool playing, bool ending) { }

    public void SetLoopActive(int deck, bool active) { }

    public void SetLoopEditing(int deck, bool editing) { }

    public void SetSections(in DeckSectionsChanged sections) { }

    public void SetPosition(int deck, double seconds) { }

    public void SetMix(in DeckMixChanged mix) { }
}
