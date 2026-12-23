namespace Sholto.App.Audio.Stems;

/// <summary>When <see cref="StemMixtureBalancer"/> believes that the stems and the track belong together. Measured on a few stretches of
/// the track; when either limit is passed the model's own Other plays instead of the track minus the other three.</summary>
public sealed class StemBalanceOptions
{
    /// <summary>How much of the track may be explained by stems at the wrong level, in dB against the track. Two loud masters whose drums
    /// were 1.3 and 1.5 times too quiet left -16.2 and -12.9 dB; the same stems at their true level at most -36.8. Higher lets more of
    /// a muted stem leak through Other; lower gives up exact playback on tracks the model merely split badly.</summary>
    public double LevelErrorLimitDb { get; set; } = -22;

    /// <summary>How many dB smaller the leftover (track minus all four stems) may get by sliding the stems in time. Stems that line up get
    /// nothing from it; a set 1203 samples late that otherwise leaves -37 dB gains over 30. Must stay above what a steady bass note alone can gain by chance.</summary>
    public double TimingGainLimitDb { get; set; } = 6;

    /// <summary>How many stretches are measured, spread evenly over the track. More costs time on every load (off the audio
    /// thread).</summary>
    public int Stretches { get; set; } = 8;

    /// <summary>Length of a stretch: half a second holds at least one beat of any dance track. A track too short for one stretch and
    /// the slide around it is not measured, and is believed.</summary>
    public TimeSpan StretchLength { get; set; } = TimeSpan.FromSeconds(0.5);

    /// <summary>How far the stems are slid either way. The decoder delays seen are 24 to 47 ms; a set further out than this fails on
    /// level, since nothing in it then lines up with the track.</summary>
    public TimeSpan MaxSlide { get; set; } = TimeSpan.FromMilliseconds(50);
}
