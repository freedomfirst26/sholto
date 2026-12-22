using Sholto.Data.Decks;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>What the section painter draws on one deck's waveform: the sections in bars, the bar grid that turns a bar into
/// seconds (<c>FirstDownbeatSec + bar * BarPeriodSec</c>), one colour per section kind (index = <see cref="DeckSectionKind"/>,
/// the minimap's palette) and the gap colour between sections. Null or empty sections, or no bar grid, draw nothing.</summary>
internal readonly record struct WaveformSectionLayer(
    IReadOnlyList<DeckSection>? Sections, double FirstDownbeatSec, double BarPeriodSec, SKColor[] Colours, SKColor Gap);
