using System.Globalization;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>Turns a position in track seconds into the "m:ss" the cue pane shows.</summary>
public sealed class CueTimeText
{
    public string Of(double sec)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, sec));
        return string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalMinutes}:{t.Seconds:00}");
    }
}
