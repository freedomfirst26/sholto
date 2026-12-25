using System.Globalization;
using Microsoft.Extensions.Options;

namespace Sholto.Interface.Bench.Soak;

/// <inheritdoc cref="ISoakCommand"/>
/// <param name="engines">Each engine that can be soaked, by the name <c>--engine</c> takes.</param>
public sealed class SoakCommand(IReadOnlyDictionary<string, Func<SoakShape, ISoakEngine>> engines, ISoakRunner runner,
    ISoakJudge judge, IOptions<SoakOptions> options, TextWriter output) : ISoakCommand
{
    private const string Native = "native";

    private readonly IReadOnlyDictionary<string, Func<SoakShape, ISoakEngine>> _engines = engines;
    private readonly ISoakRunner _runner = runner;
    private readonly ISoakJudge _judge = judge;
    private readonly SoakOptions _options = options.Value;
    private readonly TextWriter _output = output;

    public int Run(string[] args)
    {
        string engine = "managed";
        string loadName = "all";
        int decks = 4;
        var total = _options.Duration;
        for (int i = 0; i < args.Length; i += 2)
        {
            if (i + 1 >= args.Length) return Usage($"'{args[i]}' needs a value");
            string value = args[i + 1];
            switch (args[i])
            {
                case "--engine":
                    engine = value;
                    break;
                case "--load":
                    loadName = value;
                    break;
                case "--decks":
                    if (!int.TryParse(value, out decks) || decks is < 1 or > 8) return Usage("--decks takes 1 to 8");
                    break;
                case "--hours" or "--minutes":
                    if (!double.TryParse(value, CultureInfo.InvariantCulture, out double length) || !(length > 0))
                        return Usage($"{args[i]} takes a number above 0");
                    total = args[i] == "--hours" ? TimeSpan.FromHours(length) : TimeSpan.FromMinutes(length);
                    break;
                default:
                    return Usage($"unknown option '{args[i]}'");
            }
        }

        SoakLoad[] loads = loadName switch
        {
            "all" => [SoakLoad.Garbage, SoakLoad.Lasting, SoakLoad.Track],
            "garbage" => [SoakLoad.Garbage],
            "lasting" => [SoakLoad.Lasting],
            "track" => [SoakLoad.Track],
            "heavy" => [SoakLoad.Heavy],
            _ => [],
        };
        if (loads.Length == 0) return Usage($"unknown load '{loadName}'");
        if (!_engines.TryGetValue(engine, out var create))
        {
            _output.WriteLine($"the '{engine}' engine is not available to the soak; available: {string.Join(", ", _engines.Keys)}");
            return 1;
        }

        var shape = new SoakShape(decks, _options.Channels, _options.FramesPerBlock);
        var each = total / (loads.Length * 2);
        _output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"soak: {engine} engine, {decks} decks, blocks of {shape.FramesPerBlock} frames, {shape.Channels} channels, {total.TotalMinutes:F1} minutes in {loads.Length * 2} runs"));
        _output.WriteLine("No sound card is involved: one thread at normal priority calls the render on the block's clock.");

        var failures = new List<string>();
        foreach (var load in loads)
        {
            var control = RunOne(create, shape, load, allocating: false, each);
            var loaded = RunOne(create, shape, load, allocating: true, each);
            _output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"{load}: longest gap {control.Engine.LongestGapMs:F2} ms without the allocating thread, {loaded.Engine.LongestGapMs:F2} ms with it"));
            foreach (var failure in _judge.Failures(control, loaded, limitGaps: engine == Native))
                failures.Add($"{load}, {failure}");
        }

        foreach (var failure in failures) _output.WriteLine($"FAIL {failure}");
        _output.WriteLine(failures.Count == 0 ? "PASS" : $"failed: {failures.Count}");
        return failures.Count == 0 ? 0 : 1;
    }

    private SoakReading RunOne(Func<SoakShape, ISoakEngine> create, SoakShape shape, SoakLoad load, bool allocating,
        TimeSpan duration)
    {
        string name = allocating ? $"{load}" : $"{load} control";
        var last = _runner.Run(create, shape, load, allocating, duration, reading => Print(name, reading));
        Print($"{name}, end", last);
        return last;
    }

    private void Print(string name, SoakReading reading) =>
        _output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"[{name}] {reading.Elapsed.TotalMinutes:F1} min: callbacks {reading.Engine.Callbacks}, faults {reading.Engine.Faults}, dropped orders {reading.Engine.DroppedOrders}, late {reading.Engine.Late}, longest gap {reading.Engine.LongestGapMs:F2} ms, .NET GC pause total {reading.TotalPauseMs:F1} ms, longest runtime stop {reading.LongestPauseMs:F2} ms"));

    private int Usage(string problem)
    {
        _output.WriteLine($"error: {problem}");
        _output.WriteLine("soak [--engine managed|native] [--decks 4] [--hours N | --minutes N] [--load garbage|lasting|track|heavy|all]");
        _output.WriteLine("  The time is for the whole session: each load has a control run and a loaded run of equal length.");
        return 1;
    }
}
