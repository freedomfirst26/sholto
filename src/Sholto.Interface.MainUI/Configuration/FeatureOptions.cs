namespace Sholto.Interface.MainUI.Configuration;

/// <summary>Feature flags supplied via the standard <c>IOptions&lt;FeatureOptions&gt;</c>
/// pipeline. Defaults live here; a config source can override them later without
/// touching the view models.</summary>
public sealed class FeatureOptions
{
    /// <summary>Whether the stationary whole-song section "map" strip is shown above
    /// each deck. Originally parked while the beatgrid was unverified (bar-aligned
    /// sections poison on a wrong grid); re-enabled once the beatgrid became a
    /// constant-spacing grid synthesized from the beat detections.</summary>
    public bool ShowSectionMap { get; set; } = true;

    /// <summary>Phrase transitions (SHIFT + PLAY / T queues the paused deck onto the playing deck's next
    /// phrase line): the conductor, the gesture, the countdown chip between the decks and the guide entry. Off
    /// by default; switch it on with <c>{ "Features": { "PhraseTransitions": true } }</c> in <c>settings.json</c>
    /// in the user config folder (<c>~/.config/sholto</c>, <c>%APPDATA%\sholto</c>), then restart.</summary>
    public bool PhraseTransitions { get; set; }
}
