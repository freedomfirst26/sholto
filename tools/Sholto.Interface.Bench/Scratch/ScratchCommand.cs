using System.Globalization;
using Sholto.App.Audio.Output;
using Sholto.Interface.Bench.Engines;

namespace Sholto.Interface.Bench.Scratch;

/// <summary><c>scratch [--rate -1] [--seconds 2] [--stems] [--key-lock] [--out &lt;wav&gt;]</c>: one
/// platter wind through <see cref="IScratchProbe"/>, and what it measured on one line.</summary>
public sealed class ScratchCommand(IScratchProbe probe, TextWriter output)
    : IScratchCommand
{
    private const string Usage =
        "usage: scratch [--rate -1] [--seconds 2] [--stems] [--key-lock] [--out <wav>]";

    private readonly IScratchProbe _probe = probe;
    private readonly TextWriter _output = output;

    public int Run(string[] args)
    {
        double rate = -1, seconds = 2;
        bool stems = false, keyLock = false;
        string? wav = null;
        for (int i = 0; i < args.Length; i++)
        {
            bool hasValue = i + 1 < args.Length;
            if (args[i] == "--stems") stems = true;
            else if (args[i] == "--key-lock") keyLock = true;
            else if (args[i] == "--out" && hasValue) wav = args[++i];
            else if (args[i] == "--rate" && hasValue) rate = double.Parse(args[++i], CultureInfo.InvariantCulture);
            else if (args[i] == "--seconds" && hasValue) seconds = double.Parse(args[++i], CultureInfo.InvariantCulture);
            else throw new ArgumentException(Usage);
        }

        var result = _probe.Run(new ScratchProbeCase(string.Create(CultureInfo.InvariantCulture, $"wind {rate}"), rate,
            WindSeconds: seconds, Stems: stems, KeyLock: keyLock), wav);
        _output.WriteLine(result.ToString());
        return 0;
    }
}
