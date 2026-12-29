using System.Globalization;
using Microsoft.Extensions.Options;

namespace Sholto.Interface.Bench.Soak;

/// <inheritdoc cref="ISoakJudge"/>
public sealed class SoakJudge(IOptions<SoakOptions> options) : ISoakJudge
{
    private readonly SoakOptions _options = options.Value;

    public IReadOnlyList<string> Failures(SoakReading control, SoakReading loaded, bool limitGaps)
    {
        var failures = new List<string>();
        Check(failures, "control", control);
        Check(failures, "loaded", loaded);
        double limit = control.Engine.LongestGapMs * _options.GapLimitRatio;
        if (limitGaps && loaded.Engine.LongestGapMs > limit)
            failures.Add(string.Create(CultureInfo.InvariantCulture,
                $"loaded: longest gap {loaded.Engine.LongestGapMs:F2} ms is over the limit of {limit:F2} ms"));
        return failures;
    }

    private void Check(List<string> failures, string run, SoakReading reading)
    {
        if (reading.Engine.Callbacks == 0) failures.Add($"{run}: the render was never called");
        if (reading.Engine.Faults > 0) failures.Add($"{run}: {reading.Engine.Faults} faults");
        if (reading.Engine.DroppedOrders > 0)
            failures.Add($"{run}: {reading.Engine.DroppedOrders} dropped orders ({reading.FirstRefusal ?? "dropped by the engine"})");
    }
}
