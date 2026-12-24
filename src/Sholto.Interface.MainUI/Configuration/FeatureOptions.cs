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
    /// phrase line; the DJ does the mix): the conductor, the gesture, the countdown chip between the decks and the guide entry. On
    /// by default; switch it off with <c>{ "Features": { "PhraseTransitions": false } }</c> in <c>settings.json</c>
    /// in the user config folder (<c>~/.config/sholto</c>, <c>%APPDATA%\sholto</c>), then restart.</summary>
    public bool PhraseTransitions { get; set; } = true;

    /// <summary>The rekordbox library import (Settings ▸ Import rekordbox library…): the menu item, its modal and the
    /// command behind it. Off by default until it has been tried on a real library; switch it on with
    /// <c>{ "Features": { "RekordboxImport": true } }</c> in <c>settings.json</c>, then restart. What an earlier import
    /// saved loads either way.</summary>
    public bool RekordboxImport { get; set; }

    /// <summary>Whether an AI assistant may connect (the MCP adapter: a per-user Unix socket the <c>sholto-mcp</c> bridge
    /// talks to) until the AI assistant switch in Settings ▸ Settings… is first used; from then on the switch's saved choice
    /// counts and this is ignored. On by default; <c>{ "Features": { "Mcp": false } }</c> in <c>settings.json</c> starts it
    /// off. Off means nothing listens.</summary>
    public bool Mcp { get; set; } = true;

    /// <summary>Set lists: named running orders with a planned join between each two songs. Off by default until they are
    /// finished; switch it on with <c>{ "Features": { "SetLists": true } }</c> in <c>settings.json</c>, then restart.
    /// Playing a set also needs <see cref="PhraseTransitions"/> on; building one does not.</summary>
    public bool SetLists { get; set; }
}
