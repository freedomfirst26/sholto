using System.Globalization;
using Sholto.App.Audio.Output;
using Sholto.Interface.Bench.Engines;

namespace Sholto.Interface.Bench.Scratch;

/// <summary><c>scratch [--rate -1] [--seconds 2] [--stems] [--key-lock] [--out &lt;wav&gt;] [--engine managed|native]</c>: one
/// platter wind through <see cref="IScratchProbe"/>, and what it measured on one line.</summary>
public sealed class ScratchCommand(IScratchProbe managed, Func<IScratchProbe> native, EngineArgument engines, TextWriter output)
    : IScratchCommand
{
    private const string Usage =
        "usage: scratch [--rate -1] [--seconds 2] [--stems] [--key-lock] [--out <wav>] [--engine managed|native]";

    private readonly IScratchProbe _managed = managed;
    private readonly Func<IScratchProbe> _native = native;
    private readonly EngineArgument _engines = engines;
    private readonly TextWriter _output = output;

    public int Run(string[] args)
    {
        var engine = _engines.Read(args);
        double rate = -1, seconds = 2;
        bool stems = false, keyLock = false;
        string? wav = null;
        for (int i = 0; i < args.Length; i++)
        {
            bool hasValue = i + 1 < args.Length;
            if (args[i] == "--stems") stems = true;
            else if (args[i] == "--key-lock") keyLock = true;
            else if (args[i] == "--engine" && hasValue) i++;
            else if (args[i] == "--out" && hasValue) wav = args[++i];
            else if (args[i] == "--rate" && hasValue) rate = double.Parse(args[++i], CultureInfo.InvariantCulture);
            else if (args[i] == "--seconds" && hasValue) seconds = double.Parse(args[++i], CultureInfo.InvariantCulture);
            else throw new ArgumentException(Usage);
        }

        var probe = engine == AudioEngineKind.Native ? _native() : _managed;
        var result = probe.Run(new ScratchProbeCase(string.Create(CultureInfo.InvariantCulture, $"wind {rate}"), rate,
            WindSeconds: seconds, Stems: stems, KeyLock: keyLock), wav);
        _output.WriteLine(result.ToString());
        return 0;
    }
}
