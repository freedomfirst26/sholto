using Sholto.App.ProblemReports;

namespace Sholto.Host.SoundEngine;

/// <summary>The system summary with a line naming the sound engine in use, for a problem report.</summary>
public sealed class SoundEngineSummary(ISystemSummary system, bool rustPlaying) : ISystemSummary
{
    private readonly ISystemSummary _system = system;
    private readonly string _line = rustPlaying ? "Sound engine: Rust (experimental)" : "Sound engine: the usual C# one";

    public IReadOnlyList<string> Lines() => [.. _system.Lines(), _line];
}
