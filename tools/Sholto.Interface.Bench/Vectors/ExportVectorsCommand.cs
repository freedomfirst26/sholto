namespace Sholto.Interface.Bench.Vectors;

/// <summary><c>export-vectors --out &lt;dir&gt;</c>: writes the reference vectors the Rust sound engine is checked against
/// (format: docs/plans/rust-engine/frozen/vector-format.md) and prints what it wrote.</summary>
public sealed class ExportVectorsCommand(IVectorExporter exporter, TextWriter output) : IExportVectorsCommand
{
    private readonly IVectorExporter _exporter = exporter;
    private readonly TextWriter _output = output;

    public int Run(string[] args)
    {
        if (args.Length != 2 || args[0] != "--out")
            throw new ArgumentException("usage: export-vectors --out <dir>");

        var summary = _exporter.Export(args[1]);
        _output.WriteLine($"exported {summary.Units} units, {summary.Files} files, {summary.Bytes} bytes to {args[1]}");
        return 0;
    }
}
