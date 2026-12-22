namespace Sholto.Interface.MainUI.Configuration;

/// <summary>How long the main window's toast stays up, supplied via the standard <c>IOptions&lt;ToastOptions&gt;</c>
/// pipeline like <see cref="DeckViewOptions"/>. Defaults live here.</summary>
public sealed class ToastOptions
{
    /// <summary>A plain confirmation ("Added to Warmup Set"), in milliseconds.</summary>
    public int BriefMilliseconds { get; set; } = 1800;

    /// <summary>A toast that can be clicked (a saved recording opens its folder), in milliseconds: long enough to read a
    /// full path and reach it.</summary>
    public int ActionMilliseconds { get; set; } = 6000;
}
