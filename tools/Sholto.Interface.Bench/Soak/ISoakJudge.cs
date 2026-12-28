namespace Sholto.Interface.Bench.Soak;

/// <summary>Says what a loaded run and its control failed at.</summary>
public interface ISoakJudge
{
    /// <param name="limitGaps">Hold the loaded run's longest gap to the control's: the native engine's pass mark. The C#
    /// engine's gaps are reported, not judged.</param>
    /// <returns>One line per failure; none for a pass.</returns>
    IReadOnlyList<string> Failures(SoakReading control, SoakReading loaded, bool limitGaps);
}
