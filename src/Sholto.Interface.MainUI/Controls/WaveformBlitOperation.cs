using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using SkiaSharp;
using Sholto.Interface.MainUI.Controls.MemoryMarks;
using Sholto.Interface.MainUI.Controls.Playhead;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>
/// Draws the scrolling waveform on the render thread. One instance per <see cref="WaveformControl"/>, reused every
/// frame: the control records a <see cref="WaveformBlitFrame"/> with <see cref="Update"/> (UI thread) and hands this
/// same operation to the drawing context; <see cref="Render"/> copies the latest frame under a lock and draws from
/// the copy, so a frame recorded while the previous one is still being drawn never tears it. A re-render of an older
/// recording draws the newest frame, which is what is on screen next anyway.
/// </summary>
internal sealed class WaveformBlitOperation(WaveformPaints paints, IWaveformScrollSnap snap, IWaveformClashPainter clashPainter,
    IWaveformMemoryPainter memoryPainter, IWaveformTransitionPainter transitionPainter, IWaveformBeatGridLayout beatGrid, IWaveformSectionPainter sectionPainter,
    IMonotonicClock clock, IPlayheadExtrapolator playhead) : ICustomDrawOperation
{
    // Paints come from the control's WaveformPaints (per-thread cached, no per-frame allocation).

    private readonly WaveformPaints _paints = paints;
    private readonly IWaveformScrollSnap _snap = snap;
    private readonly IWaveformClashPainter _clashPainter = clashPainter;
    private readonly IWaveformMemoryPainter _memoryPainter = memoryPainter;
    private readonly IWaveformTransitionPainter _transitionPainter = transitionPainter;
    private readonly IWaveformBeatGridLayout _beatGrid = beatGrid;
    private readonly IWaveformSectionPainter _sectionPainter = sectionPainter;
    private readonly IMonotonicClock _clock = clock;
    private readonly IPlayheadExtrapolator _playhead = playhead;   // render thread only
    private readonly Lock _gate = new();
    private WaveformBlitFrame _frame;

    /// <summary>Records the next frame to draw. UI thread.</summary>
    public void Update(in WaveformBlitFrame frame)
    {
        lock (_gate) _frame = frame;
    }

    private WaveformBlitFrame Latest()
    {
        lock (_gate) return _frame;
    }

    public Rect Bounds
    {
        get { lock (_gate) return _frame.Bounds; }
    }

    public bool HitTest(Point p) => Bounds.Contains(p);
    public bool Equals(ICustomDrawOperation? other) => false;
    public void Dispose() { }

    public void Render(ImmediateDrawingContext context)
    {
        var leaseFeature = (ISkiaSharpApiLeaseFeature?)context.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature));
        if (leaseFeature is null) return;
        using var lease = leaseFeature.Lease();
        var canvas = lease.SkCanvas;
        var f = Latest();
        // Guard: never let a runaway 0 collapse the window to zero width.
        double peaksPerPixel = f.PeaksPerPixel > 0.001 ? f.PeaksPerPixel : 1.0;

        int dstW = (int)f.Bounds.Width;
        int dstH = (int)f.Bounds.Height;
        canvas.Clear(f.BgColor);

        // Snap the scroll to whole device pixels (see WaveformScrollSnap) and draw EVERYTHING —
        // body and overlays — from the snapped position, so they stay locked together.
        // The position is worked out from the clock NOW (the draw instant), before the snap, so body and overlays stay locked.
        double drawPosition = _playhead.At(f.PlayPosition, f.AnchorTicks, f.PlayRatePerSec, f.IsAdvancing, _clock.Ticks);
        double playPosition = drawPosition;
        var device = canvas.TotalMatrix;
        // Bake columns per logical pixel: one logical pixel shows peaksPerPixel grid peaks, which is this many bake columns.
        double colsPerPx = f.Bake is not null && f.Peaks is { Min.Length: > 0 } ? peaksPerPixel * f.Bake.TotalColumns / f.Peaks.Min.Length : 0;
        if (f.Bake is not null && f.Peaks is not null && f.Peaks.Min.Length > 0)
            playPosition = _snap.SnapPosition(drawPosition, f.Bake.TotalColumns, dstW, colsPerPx, device.ScaleX, device.TransX);

        if (f.Bake is not null && f.Peaks is not null && f.Peaks.Min.Length > 0)
        {
            // The bake's columns need not match the grid peaks' (the RGB detail has 3.2 per peak), so work in
            // BAKE columns (colsPerPx above).
            // PlaybackSpeed > 1 → more source columns per pixel (compressed look); < 1 → fewer (stretched).
            // Mirrors how the beat grid is drawn below so visuals stay locked together at any tempo.
            int totalCols = f.Bake.TotalColumns;
            double centerCol = playPosition * totalCols; // keep sub-pixel precision
            double halfCols = dstW * colsPerPx / 2.0;
            double srcStart = centerCol - halfCols;
            double srcEnd = centerCol + halfCols;

            // Only the part of the window that lies on the track is drawn; its dst position is in screen
            // pixels (source columns divided by columns per pixel), so edge clipping at non-unity tempo
            // does not drift from the live-drawn downbeat lines.
            double visStart = Math.Max(0, srcStart);
            double visEnd = Math.Min(totalCols, srcEnd);
            if (visEnd > visStart)
            {
                // Several bake columns per device pixel: minify with mipmaps so a thin front is averaged, not skipped.
                // Up to about one per device pixel, sample the nearest so every column keeps its hard edge.
                double deviceColsPerPx = colsPerPx / device.ScaleX;
                bool minify = deviceColsPerPx > f.MinifyAboveColsPerDevicePx;
                int tileW = f.Bake.TileWidth;
                int first = (int)(visStart / tileW);
                int last = Math.Min(f.Bake.Tiles.Length - 1, (int)((visEnd - 1e-6) / tileW));
                for (int t = first; t <= last; t++)
                {
                    double tileStart = (double)t * tileW;
                    double a = Math.Max(visStart, tileStart);
                    double b = Math.Min(visEnd, tileStart + f.Bake.Tiles[t].Width);
                    if (b <= a) continue;
                    var tile = f.Bake.Tiles[t];
                    var src = new SKRect((float)(a - tileStart), 0, (float)(b - tileStart), tile.Height);
                    var dst = new SKRect((float)((a - srcStart) / colsPerPx), 0, (float)((b - srcStart) / colsPerPx), dstH);
                    if (minify)
                        canvas.DrawImage(tile, src, dst, _paints.BlitMinify);
                    else
                        canvas.DrawImage(tile, src, dst, _paints.BlitNearest);
                }
            }
        }

        // Section colour band along the top edge, under every overlay below (so beat ticks, loop brackets and cue tabs paint over it).
        // Covers the whole width, the future side included; same time to screen mapping as the beatgrid.
        if (f.Sections.Sections is { Count: > 0 })
        {
            var sref = (f.GridPeaks is { Min.Length: > 0 }) ? f.GridPeaks
                     : (f.Peaks is { Min.Length: > 0 })     ? f.Peaks : null;
            if (sref is not null)
            {
                double sspp = sref.SecondsPerPeak;
                _sectionPainter.Draw(canvas, f.Sections, dstW, playPosition * sref.Min.Length * sspp, 1.0 / (sspp * peaksPerPixel));
            }
        }

        // Vocal-presence rectangles — the 4th layer, drawn over the frequency
        // bands. Solid green blocks wherever the isolated vocal stem is active,
        // so you can see the vocals in the track at a glance. Deliberately NOT a
        // waveform — a flat block per contiguous vocal span. The playhead and
        // beatgrid draw on top, so they stay readable. Same time→screen mapping
        // as the grid, so the blocks stay locked at any tempo.
        if (f.VocalRegions is { Length: > 0 })
        {
            var vref = (f.GridPeaks is { Min.Length: > 0 }) ? f.GridPeaks
                     : (f.Peaks is { Min.Length: > 0 })     ? f.Peaks : null;
            if (vref is not null)
            {
                int vtotal = vref.Min.Length;
                float vcenter = (float)(playPosition * vtotal);
                double vspp = vref.SecondsPerPeak;
                // Green when the vocal stem is audible, grey when it's muted — so
                // muting VOX greys out the sections where the vocals are.
                _paints.Vocal.Color = f.VocalsActive ? f.Live.VocalActive : f.Live.VocalInactive;
                const float bandH = 6f; // a thick line centred in the lane, not a tall block
                float y0 = (dstH - bandH) / 2f;

                foreach (var (s, e) in f.VocalRegions)
                {
                    // Column-index → screen-x (same transform as the waveform blit/grid).
                    float x0 = (float)(((s / vspp) - vcenter) / peaksPerPixel) + dstW / 2f;
                    float x1 = (float)(((e / vspp) - vcenter) / peaksPerPixel) + dstW / 2f;
                    if (x1 <= 0 || x0 >= dstW) continue;
                    float cx0 = Math.Max(0, x0), cx1 = Math.Min(dstW, x1);
                    canvas.DrawRect(cx0, y0, cx1 - cx0, bandH, _paints.Vocal);
                }
            }
        }

        // Vocal-clash warning over both decks' vocal lanes: same time to screen mapping as the lane above.
        if (f.Clash.Spans is { Length: > 0 } || f.Clash.Now)
        {
            var cref = (f.GridPeaks is { Min.Length: > 0 }) ? f.GridPeaks
                     : (f.Peaks is { Min.Length: > 0 })     ? f.Peaks : null;
            if (cref is not null)
            {
                double cspp = cref.SecondsPerPeak;
                _clashPainter.Draw(canvas, f.Clash, f.VocalRegions, dstW, dstH,
                    playPosition * cref.Min.Length * cspp, 1.0 / (cspp * peaksPerPixel));
            }
        }

        // Debug grid-fit marks: a thin bar on the bottom edge under each bar whose beats sit off the grid.
        // Same time→screen mapping as the vocal blocks, so each mark stays locked to its bar at any tempo.
        if (f.GridFitMarks is { Length: > 0 })
        {
            var gref = (f.GridPeaks is { Min.Length: > 0 }) ? f.GridPeaks
                     : (f.Peaks is { Min.Length: > 0 })     ? f.Peaks : null;
            if (gref is not null)
            {
                float gcenter = (float)(playPosition * gref.Min.Length);
                double gspp = gref.SecondsPerPeak;
                const float markH = 3f;
                _paints.Vocal.Color = f.Live.GridFitMark;
                foreach (var (s, e) in f.GridFitMarks)
                {
                    float x0 = (float)(((s / gspp) - gcenter) / peaksPerPixel) + dstW / 2f;
                    float x1 = (float)(((e / gspp) - gcenter) / peaksPerPixel) + dstW / 2f;
                    if (x1 <= 0 || x0 >= dstW) continue;
                    float cx0 = Math.Max(0, x0), cx1 = Math.Min(dstW, x1);
                    canvas.DrawRect(cx0, dstH - markH, cx1 - cx0, markH, _paints.Vocal);
                }
            }
        }

        // Active loop band — translucent stripe spanning the loop region.
        // Drawn before the playhead so the head stays on top; uses the same
        // refPeaks time mapping as the beatgrid, so it stays locked at any
        // tempo and survives all-stems-off (the band itself doesn't depend
        // on a body waveform existing).
        var loopTimeRef = (f.GridPeaks is { Min.Length: > 0 }) ? f.GridPeaks
                        : (f.Peaks is { Min.Length: > 0 })     ? f.Peaks
                        : null;
        if (f.LoopStartSec is double loopS && f.LoopEndSec is double loopE
            && loopE > loopS && loopTimeRef is not null)
        {
            double lpSpp = loopTimeRef.SecondsPerPeak;
            int totalPeaks = loopTimeRef.Min.Length;
            float lpCenter = (float)(playPosition * totalPeaks);
            float xStart = (float)(((loopS / lpSpp) - lpCenter) / peaksPerPixel) + dstW / 2f;
            float xEnd   = (float)(((loopE / lpSpp) - lpCenter) / peaksPerPixel) + dstW / 2f;
            if (xEnd > 0 && xStart < dstW)
            {
                float x0 = Math.Max(0, xStart);
                float x1 = Math.Min(dstW, xEnd);
                _paints.Loop.Color = f.LoopColor;
                canvas.DrawRect(x0, 0, x1 - x0, dstH, _paints.Loop);

                // Bright edge stripes at loop-in and loop-out — full-opacity
                // accent so the region reads as a clearly bounded box rather
                // than a vague tint. Only draws the edge if it's actually
                // on-screen (clipped sides skip it).
                var edgeColor = new SKColor(f.LoopColor.Red, f.LoopColor.Green, f.LoopColor.Blue, 0xFF);
                _paints.Loop.Color = edgeColor;
                _paints.Loop.Style = SKPaintStyle.Stroke;
                _paints.Loop.StrokeWidth = 2;
                if (xStart >= 0)     canvas.DrawLine(xStart, 0, xStart, dstH, _paints.Loop);
                if (xEnd   <= dstW)  canvas.DrawLine(xEnd,   0, xEnd,   dstH, _paints.Loop);
                _paints.Loop.Style = SKPaintStyle.Fill; // restore for next frame
            }
        }

        // Memory cues, saved loops, hot cues, the pending loop-in and the running loop's handles: drawn before the
        // playhead so no flag or name paints over it; the same time→screen mapping as the loop band above.
        if (loopTimeRef is not null)
        {
            double mSpp = loopTimeRef.SecondsPerPeak;
            _memoryPainter.Draw(canvas, f.Memory, dstW, dstH, playPosition * loopTimeRef.Min.Length * mSpp, 1.0 / (mSpp * peaksPerPixel));
        }

        // Phrase transition: the line, the window's tint and the countdown, over the clash layer and above the memory glyphs (the
        // saved-loops plan's rule), under the playhead; same mapping.
        if (f.Transition.Window is not null)
        {
            var tref = (f.GridPeaks is { Min.Length: > 0 }) ? f.GridPeaks
                     : (f.Peaks is { Min.Length: > 0 })     ? f.Peaks : null;
            if (tref is not null)
            {
                double tspp = tref.SecondsPerPeak;
                _transitionPainter.Draw(canvas, f.Transition, dstW, dstH,
                    playPosition * tref.Min.Length * tspp, 1.0 / (tspp * peaksPerPixel));
            }
        }

        // Dark halo (5 px, background colour) under the 3 px playhead: a 1 px outline each side.
        // Odd widths centred on the middle pixel's centre keep both edges on whole device pixels.
        _paints.HeadHalo.Color = f.BgColor;
        _paints.Head.Color = f.Live.Playhead;
        float headX = dstW / 2 + 0.5f;
        canvas.DrawLine(headX, 0, headX, dstH, _paints.HeadHalo);
        canvas.DrawLine(headX, 0, headX, dstH, _paints.Head);

        // Gain overlay: a thin horizontal line where Y = 0 means 100% (top) and
        // Y = dstH means 0%. So gain=1 → top, gain=0 → bottom. Drawn only once the
        // channel fader has been measured — an unmeasured level is not rendered.
        if (f.GainKnown)
        {
            float gainY = (float)((1.0 - Math.Clamp(f.Gain, 0, 1)) * dstH);
            _paints.Gain.Color = f.GainColor;
            canvas.DrawLine(0, gainY, dstW, gainY, _paints.Gain);
        }

        // Time-mapping reference for every live overlay below. Prefer GridPeaks
        // (the always-on basic peaks) so the beatgrid keeps scrolling when every
        // stem is muted and the stem body has gone empty. Fall back to body peaks
        // if grid peaks haven't landed yet.
        var refPeaks = (f.GridPeaks is { Min.Length: > 0 }) ? f.GridPeaks
                     : (f.Peaks is { Min.Length: > 0 })     ? f.Peaks
                     : null;
        double? refSecondsPerPeak = refPeaks is null ? null
            : refPeaks.SecondsPerPeak;
        int refTotalPeaks = refPeaks?.Min.Length ?? 0;
        float refCenterPeak = (float)(playPosition * refTotalPeaks);

        // Downbeat lines and beat ticks: only the visible window of the grid is walked (WaveformBeatGridLayout).
        if (refSecondsPerPeak is double gridSpp && (f.Beats is { Length: > 0 } || f.Downbeats is { Length: > 0 }))
            _beatGrid.Layout(f.Beats, f.Downbeats, gridSpp, refCenterPeak, peaksPerPixel, dstW);
        else
            _beatGrid.Layout(null, null, 0, 0, 1, dstW);

        // Full-height downbeat guides — always on. Acts as a fixed yellow grid
        // so the user can eyeball alignment between decks at a glance.
        // Vertical lines look fine without AA, and AA on N lines per frame
        // across two decks is a real cost on Skia's CPU rasteriser.
        var downbeatXs = _beatGrid.DownbeatXs;
        if (downbeatXs.Length > 0)
        {
            _paints.Db.Color = f.DownbeatColor;
            var dbPaint = _paints.Db;
            foreach (var x in downbeatXs) canvas.DrawLine(x, 0, x, dstH, dbPaint);
        }

        // Small white beat ticks along the top edge — non-downbeat beats only,
        // downbeats already get the full-height yellow line above. Lives in
        // the live overlay (not the baked image) so it keeps scrolling when
        // the stem body is empty.
        var tickXs = _beatGrid.TickXs;
        if (tickXs.Length > 0)
        {
            _paints.BeatTick.Color = f.Live.BeatTick;
            foreach (var x in tickXs) canvas.DrawLine(x, 0, x, 5, _paints.BeatTick);
        }

        // The deck's cue point (the transport CUE button's): a full-height line with a triangular flag, in its own colour
        // so it reads apart from the saved markers.
        if (f.CuePointSec is double cueSec && refSecondsPerPeak is double cueSpp)
        {
            float x = (float)(((cueSec / cueSpp) - refCenterPeak) / peaksPerPixel) + dstW / 2f;
            if (x >= -8 && x < dstW + 8)
            {
                var cp = _paints.Marker;
                cp.Style = SKPaintStyle.Stroke; cp.StrokeWidth = 4; cp.Color = f.Live.Edge;
                canvas.DrawLine(x, 0, x, dstH, cp);
                cp.StrokeWidth = 2; cp.Color = f.Live.CuePoint;
                canvas.DrawLine(x, 0, x, dstH, cp);
                cp.Style = SKPaintStyle.Fill;
                using var flag = new SKPath();
                flag.MoveTo(x - 8, 0); flag.LineTo(x + 8, 0); flag.LineTo(x, 14); flag.Close();
                cp.Color = f.Live.Edge; canvas.DrawPath(flag, cp);
                using var inner = new SKPath();
                inner.MoveTo(x - 6, 1); inner.LineTo(x + 6, 1); inner.LineTo(x, 11); inner.Close();
                cp.Color = f.Live.CuePoint; canvas.DrawPath(inner, cp);
            }
        }

        // Magnetic glow: when both decks are beat-locked-ish, paint a bright
        // green stripe at the top and bottom of the nearest beat in each deck.
        if (f.MagneticGlowSec >= 0 && refSecondsPerPeak is double mgSpp)
        {
            float beatCol = (float)(f.MagneticGlowSec / mgSpp);
            float x = (float)((beatCol - refCenterPeak) / peaksPerPixel) + dstW / 2f;
            if (x >= -2 && x < dstW + 2)
            {
                _paints.Glow.Color = f.Live.Glow;
                _paints.Glow.StrokeWidth = f.IsScrubbing ? 3 : 4;
                var glow = _paints.Glow;
                if (f.IsScrubbing)
                {
                    // Full-height guide line while the user is actively turning the
                    // jog wheel — makes it obvious when the two decks' greens align.
                    canvas.DrawLine(x, 0, x, dstH, glow);
                }
                else
                {
                    canvas.DrawLine(x, 0, x, 16, glow);
                    canvas.DrawLine(x, dstH - 16, x, dstH, glow);
                }
            }
        }
    }
}
