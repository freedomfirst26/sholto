namespace Sholto.Interface.Bench.LoadStall;

/// <summary>The <c>load-stall</c> subcommand.</summary>
public interface ILoadStallCommand
{
    /// <summary>Runs it; returns the process exit code.</summary>
    int Run(string[] args);
}
