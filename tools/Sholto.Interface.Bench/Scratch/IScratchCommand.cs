namespace Sholto.Interface.Bench.Scratch;

/// <summary>The <c>scratch</c> subcommand.</summary>
public interface IScratchCommand
{
    /// <summary>Runs it; returns the process exit code.</summary>
    int Run(string[] args);
}
