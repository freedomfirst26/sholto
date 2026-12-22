namespace Sholto.App.Analysis.Scheduling;

/// <summary>A machine with none of the helpers: children start directly.</summary>
public sealed class NoBackgroundToolProbe : IBackgroundToolProbe
{
    public bool Has(string program) => false;
    public bool CanRunUserScope() => false;
}
