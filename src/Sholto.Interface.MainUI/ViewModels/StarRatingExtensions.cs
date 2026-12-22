namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Star-click rules shared by the Track List and the search results.</summary>
public static class StarRatingExtensions
{
    /// <summary>The most stars a song can have.</summary>
    public const int MaxStars = 5;

    /// <summary>The rating after star <paramref name="clicked"/> (1 to 5) is clicked on a song rated <paramref name="current"/>:
    /// that many stars, or 0 when it is already the rating (a second click clears it).</summary>
    public static int AfterClick(this int current, int clicked) =>
        clicked < 1 || clicked > MaxStars ? current : clicked == current ? 0 : clicked;
}
