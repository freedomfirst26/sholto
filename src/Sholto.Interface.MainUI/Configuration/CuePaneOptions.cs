namespace Sholto.Interface.MainUI.Configuration;

/// <summary>Each deck's hot-cue pane (the list whose edge is the tab, sliding out over the waveform), supplied via the
/// standard <c>IOptions&lt;CuePaneOptions&gt;</c> pipeline.</summary>
public sealed class CuePaneOptions
{
    /// <summary>How long the list takes to slide out, in milliseconds.</summary>
    public double SlideMs { get; set; } = 240;

    /// <summary>How long the list takes to slide back, in milliseconds.</summary>
    public double CloseMs { get; set; } = 170;

    /// <summary>How long the closed tab takes to slide out to its numbered flags on hover, and back, in milliseconds.</summary>
    public double HoverMs { get; set; } = 110;

    /// <summary>The part of the open slide (its start) and of the close slide (its end) over which the flags grow from
    /// slivers to full size, or shrink back; 0 to 1.</summary>
    public double FlagGrowShare { get; set; } = 0.3;
}
