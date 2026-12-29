namespace Sholto.Host.Crash;

/// <summary>A fatal error found in a run's error output: its first line, and that line with those around it.</summary>
public sealed record FatalErrorText(string Headline, IReadOnlyList<string> Lines);
