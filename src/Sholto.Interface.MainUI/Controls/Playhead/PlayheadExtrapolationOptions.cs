namespace Sholto.Interface.MainUI.Controls.Playhead;

/// <summary>Tuning for <see cref="PlayheadExtrapolator"/>. The waveform is created by XAML, so it holds the defaults directly.</summary>
public sealed class PlayheadExtrapolationOptions
{
    /// <summary>The longest the playhead is carried forward from its last audio stamp, so a stalled audio callback cannot run it away.</summary>
    public double MaxExtrapolationSec { get; set; } = 0.05;

    /// <summary>One audio period. A step backwards smaller than this is estimation noise and is held; it is also the smallest move
    /// treated as a seek.</summary>
    public double JumpSec { get; set; } = 0.02;
}
