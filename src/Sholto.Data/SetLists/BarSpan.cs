namespace Sholto.Data.SetLists;

/// <summary>A run of whole bars. Bars count from 0, the first downbeat.</summary>
public sealed record BarSpan(int StartBar, int Bars);
