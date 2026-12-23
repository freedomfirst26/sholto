using Sholto.Data.Cues;
using Sholto.Data.Mixer;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>What the memory painter draws on one deck's waveform: the memory cues and saved loops, the hot cues,
/// the pending loop-in and the running loop (all in track seconds; null draws nothing), which saved loop is the
/// running one, and the colours: the eight cue colours (index = <see cref="CueColour"/>), the loop colour (the
/// running loop's handles and the pending loop-in), the background and the dark contrast edge.</summary>
internal readonly record struct WaveformMemoryLayer(
    MemoryPoint[]? Points, HotCue[]? HotCues, double? PendingInSec, double? LoopStartSec, double? LoopEndSec, int? RunningSavedLoopId,
    SKColor[] Cues, SKColor Loop, SKColor Background, SKColor Edge);
