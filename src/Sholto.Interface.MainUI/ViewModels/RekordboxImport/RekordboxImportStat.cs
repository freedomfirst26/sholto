using System.Globalization;

namespace Sholto.Interface.MainUI.ViewModels.RekordboxImport;

/// <summary>One chip on the finished import's summary row: an icon (looked up in the theme's resources by
/// <paramref name="IconKey"/>), its count, and <paramref name="Title"/> as the icon's hover text.</summary>
public sealed record RekordboxImportStat(string IconKey, string Title, int Count)
{
    /// <summary>The count with thousands separators, e.g. "1,204".</summary>
    public string CountText => Count.ToString("N0", CultureInfo.InvariantCulture);
}
