namespace Sholto.Music;

/// <summary>Common time (4/4), the metre assumed wherever a song's own metre is not known. The beat analysis can also
/// find 3 beats in a bar: code that holds a beat grid takes the number from the grid, not from here.</summary>
public static class CommonTime
{
    /// <summary>Beats in a bar of 4/4.</summary>
    public const int BeatsPerBar = 4;
}
