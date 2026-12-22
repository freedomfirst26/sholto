namespace Sholto.Interface.MainUI.Configuration;

/// <summary>How a mouse click changes a star rating, supplied via the standard <c>IOptions&lt;RatingClickOptions&gt;</c>
/// pipeline like <see cref="GlanceViewOptions"/>. Defaults live here.</summary>
public sealed class RatingClickOptions
{
    /// <summary>How long, in milliseconds, a first click on a rated song's stars stays armed waiting for the second
    /// click on the same star that commits the change.</summary>
    public int ConfirmWindowMs { get; set; } = 3000;
}
