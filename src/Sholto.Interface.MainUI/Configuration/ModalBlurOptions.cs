namespace Sholto.Interface.MainUI.Configuration;

/// <summary>How the window looks behind an open modal: the content under it is blurred (a frosted backdrop) and
/// only lightly dimmed. Supplied via the standard <c>IOptions&lt;ModalBlurOptions&gt;</c> pipeline; defaults live here.</summary>
public sealed class ModalBlurOptions
{
    /// <summary>Gaussian blur radius, in device-independent pixels, put on the content behind a modal. 0 turns the blur off.</summary>
    public double BlurRadius { get; set; } = 14;

    /// <summary>How long the blur takes to grow from nothing to <see cref="BlurRadius"/> (and back), in milliseconds.
    /// 0 applies it at once.</summary>
    public int FadeMilliseconds { get; set; } = 150;

    /// <summary>Multiplier on the alpha of the theme's <c>scrim</c> colour: the dark veil over the blurred content.
    /// 0 is no veil, 1 is the theme's scrim as written.</summary>
    public double ScrimOpacity { get; set; } = 0.5;
}
