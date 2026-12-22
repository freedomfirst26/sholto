namespace Sholto.Interface.MainUI.Controls;

/// <summary>Where the waveform's downbeat lines and beat ticks go this frame, in screen x.</summary>
internal interface IWaveformBeatGridLayout
{
    /// <summary>Screen x of each downbeat line to draw this frame, left to right.</summary>
    ReadOnlySpan<float> DownbeatXs { get; }

    /// <summary>Screen x of each beat tick (beats that are not downbeats) to draw this frame, left to right.</summary>
    ReadOnlySpan<float> TickXs { get; }

    /// <summary>Lays out one frame. <paramref name="centerPeak"/> is the play position in reference peaks (the
    /// playhead's column), <paramref name="peaksPerPixel"/> how many peaks one screen pixel shows.</summary>
    void Layout(double[]? beats, double[]? downbeats, double secondsPerPeak, float centerPeak, double peaksPerPixel, int width);
}
