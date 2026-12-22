namespace Sholto.Interface.MainUI.Configuration;

/// <summary>Each deck's hot-cue pane (the card that slides in over the waveform from the cue chip), supplied via the
/// standard <c>IOptions&lt;CuePaneOptions&gt;</c> pipeline.</summary>
public sealed class CuePaneOptions
{
    /// <summary>How long the card takes to slide in, in milliseconds.</summary>
    public double SlideMs { get; set; } = 220;

    /// <summary>How long the card takes to slide back out, in milliseconds.</summary>
    public double CloseMs { get; set; } = 160;
}
