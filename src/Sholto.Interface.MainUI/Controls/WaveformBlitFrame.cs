using Avalonia;
using Sholto.Data.Appearance;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;
using SkiaSharp;
using Sholto.Interface.MainUI.Controls.MemoryMarks;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>
/// Everything one frame of the scrolling waveform draws from, recorded on the UI thread and handed to the control's
/// single <see cref="WaveformBlitOperation"/> (<see cref="WaveformBlitOperation.Update"/>). A struct, so recording
/// a frame allocates nothing; the operation copies it under a lock and draws from its copy on the render thread.
/// </summary>
internal readonly record struct WaveformBlitFrame(
    Rect Bounds,
    WaveformBake? Bake,
    WaveformPeaks? Peaks,
    WaveformPeaks? GridPeaks,
    double PlayPosition,   // at AnchorTicks; the operation extrapolates it to the draw instant
    double PeaksPerPixel,
    double MinifyAboveColsPerDevicePx,
    double Gain,
    bool GainKnown,
    double MagneticGlowSec,
    bool IsScrubbing,
    double[]? Beats,
    double[]? Downbeats,
    double? LoopStartSec,
    double? LoopEndSec,
    SKColor DownbeatColor,
    SKColor GainColor,
    SKColor LoopColor,
    (double Start, double End)[]? VocalRegions,
    bool VocalsActive,
    SKColor BgColor,
    WaveformLiveColours Live,
    double? CuePointSec,
    (double Start, double End)[]? GridFitMarks,
    WaveformClashLayer Clash,
    WaveformMemoryLayer Memory,
    WaveformTransitionLayer Transition,
    WaveformSectionLayer Sections,
    long AnchorTicks = 0,
    bool IsAdvancing = false,
    double PlayRatePerSec = 0);
