namespace Sholto.Interface.Bench.Vectors;

/// <summary>The <c>export-vectors</c> subcommand.</summary>
public interface IExportVectorsCommand
{
    /// <summary>Runs with the arguments after the subcommand name; returns the exit code.</summary>
    int Run(string[] args);
}
