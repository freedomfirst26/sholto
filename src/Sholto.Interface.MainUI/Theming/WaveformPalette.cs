using System.Collections.Generic;
using Avalonia.Media;

namespace Sholto.Interface.MainUI.Theming;

/// <summary>
/// Every colour <see cref="Sholto.Interface.MainUI.Controls.WaveformControl"/> draws. Comes from
/// an optional "waveform" JSON section (<see cref="SholtoThemeFactory"/>); any key —
/// or the whole section — left out is filled by <see cref="WaveformPaletteFactory"/> so no
/// theme needs editing to stay valid. Alpha is part of the colour: the defaults
/// carry the same alphas the control used to hard-code.
/// High, Vocal, VocalInactive, SnapGlow, GridEdit, Edge, RgbLow/RgbMid/RgbHigh, ThreeBandLow/LowMid/Mid/High, CuePoint, GridFitMark and VocalClash default to the values in
/// <c>defaults.json</c> (base colours; alphas the control applies stay in code).
/// <see cref="Cues"/> holds the eight cue colours (memory cues, saved loops, hot cues), indexed by
/// <c>(int)</c><see cref="Sholto.Data.Mixer.CueColour"/>; they come from the theme's top-level "cues" group, else
/// <c>defaults.json</c> <c>cues.*</c>.
/// <see cref="Transition"/> is the theme's top-level "transition" colour, else its primary (no defaults.json entry).
/// </summary>
public sealed record WaveformPalette(
    Color Background,   // baked image background
    Color Low,          // bass band
    Color Mid,
    Color Downbeat,     // bar guide line
    Color BeatTick,     // per-beat tick
    Color Playhead,
    Color Marker,       // user markers / cue pins
    Color Gain,         // channel/crossfader gain line
    Color Loop,         // active loop band (translucent)
    Color High,         // innermost band
    Color Vocal,        // vocal lane, active
    Color VocalInactive,
    Color SnapGlow,     // beat-snap glow
    Color GridEdit,     // loop/grid tint once the grid was nudged
    Color Edge,         // waveform edge outline (base colour)
    Color RgbLow,       // RGB style: bass weight colour
    Color RgbMid,       // RGB style: mid weight colour
    Color RgbHigh,      // RGB style: high weight colour
    Color ThreeBandLow,    // 3-BAND style: bass-only colour (Rekordbox blue)
    Color ThreeBandLowMid, // 3-BAND style: where bass and mids overlap (brown)
    Color ThreeBandMid,    // 3-BAND style: mid-only colour (amber)
    Color ThreeBandHigh,   // 3-BAND style: highs (white)
    Color CuePoint,     // the transport CUE button's cue point marker
    Color GridFitMark,  // debug: the mark under a bar whose beats sit off the grid
    Color VocalClash,   // vocal-clash warning: hatch, edge bars, flag and frame where both decks' vocals overlap
    Color Transition,   // phrase transition: the window and countdown (the theme's "transition", else primary)
    Color Deck1,        // deck 1's own colour (the theme's "load.deck1"): its level line while a transition mixes
    Color Deck2,        // deck 2's own colour ("load.deck2")
    IReadOnlyList<Color> Cues); // the eight cue colours, index = (int)CueColour: pink, red, orange, yellow, green, aqua, blue, purple
