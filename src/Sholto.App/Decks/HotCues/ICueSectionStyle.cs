namespace Sholto.App.Decks.HotCues;

/// <summary>Works out the colour and automatic name of a hot cue from the song section a second falls in.</summary>
public interface ICueSectionStyle
{
    /// <summary>The look for <paramref name="sec"/> on the deck's current sections, or null when no section holds it
    /// (no sections yet, or colour-by-section is off).</summary>
    CueSectionLook? Describe(IDeckSession deck, double sec);
}
