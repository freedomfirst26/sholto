namespace Sholto.Interface.Bench.LoadStall;

/// <summary><c>load-stall [--dir &lt;fixture folder&gt;] [--gc-policy-off]</c>: generates the scenario's tracks (once, into the folder, default a
/// temp folder), runs <see cref="ILoadStallProbe"/> and prints the callback timing and each load's GC cost. Exits 1 when a
/// callback came late.</summary>
public sealed class LoadStallCommand(ILoadStallProbe probe, ILoadStallFixtureFactory fixtures, ILoadStallFixtureWriter fixtureWriter,
    LoadStallOptions options, TextWriter output)
    : ILoadStallCommand
{
    private const string GcPolicyOffArgument = "--gc-policy-off";

    private readonly ILoadStallProbe _probe = probe;
    private readonly ILoadStallFixtureFactory _fixtures = fixtures;
    private readonly ILoadStallFixtureWriter _fixtureWriter = fixtureWriter;
    private readonly LoadStallOptions _options = options;
    private readonly TextWriter _output = output;

    /// <inheritdoc/>
    public int Run(string[] args)
    {
        int dirAt = Array.IndexOf(args, "--dir");
        string dir = dirAt >= 0 && dirAt + 1 < args.Length
            ? args[dirAt + 1]
            : Path.Combine(Path.GetTempPath(), "sholto-bench-load-stall");
        var fixture = _fixtures.Create(dir, _options);
        _fixtureWriter.Write(fixture, _options);
        var report = _probe.Run(fixture, args.Contains(GcPolicyOffArgument));
        foreach (var line in report.Lines()) _output.WriteLine(line);
        return report.Timing.LateCallbacks == 0 ? 0 : 1;
    }
}
