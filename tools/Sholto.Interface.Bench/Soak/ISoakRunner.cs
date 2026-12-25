namespace Sholto.Interface.Bench.Soak;

/// <summary>Runs one engine under one load for one length of time.</summary>
public interface ISoakRunner
{
    /// <param name="create">Builds the engine for this run.</param>
    /// <param name="allocating">False for the control run: the same heap, no allocating thread.</param>
    /// <param name="report">Told the counts at each report interval.</param>
    /// <returns>The counts at the end.</returns>
    SoakReading Run(Func<SoakShape, ISoakEngine> create, SoakShape shape, SoakLoad load, bool allocating, TimeSpan duration,
        Action<SoakReading> report);
}
