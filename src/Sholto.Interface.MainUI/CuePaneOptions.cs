namespace Sholto.Interface.MainUI;

/// <summary>Each deck's slide-out cue panel, supplied via the standard <c>IOptions&lt;CuePaneOptions&gt;</c> pipeline.
/// Defaults live here; a dragged width and the open state are kept in settings and win after the first run.</summary>
public sealed class CuePaneOptions
{
    /// <summary>A panel's width until its edge is dragged, in pixels.</summary>
    public double DefaultWidth { get; set; } = 460;

    /// <summary>The narrowest the panel may be dragged, so the pads stay readable.</summary>
    public double MinWidth { get; set; } = 300;

    /// <summary>The widest the panel may be dragged.</summary>
    public double MaxWidth { get; set; } = 640;

    /// <summary>The width of the Cues tab on the deck's right edge, in pixels.</summary>
    public double TabWidth { get; set; } = 16;

    /// <summary>How long the panel takes to slide back, in milliseconds.</summary>
    public double CloseMs { get; set; } = 120;

    /// <summary>How long the panel takes to slide out, in milliseconds.</summary>
    public double SlideMs { get; set; } = 150;

    /// <summary>Start with the panels slid out (first run only; after that the remembered state wins).</summary>
    public bool StartOpen { get; set; }
}
