using Microsoft.Extensions.Options;

namespace Sholto.Host.Crash;

/// <summary>See <see cref="IFatalErrorFinder"/>. Goes by how the line starts, and keeps only the lines it needs, so a
/// long error output is read without holding it in memory.</summary>
public sealed class FatalErrorFinder(IOptions<ErrorCaptureOptions> options) : IFatalErrorFinder
{
    // The .NET runtime's, then the C and C++ libraries' (heap corruption and the like).
    private readonly string[] _starts =
    [
        "Fatal error", "Unhandled exception", "Process terminated", "Stack overflow", "Internal CLR error", "Out of memory",
        "free(): ", "malloc(): ", "realloc(): ", "malloc_consolidate(): ", "double free or corruption", "corrupted ",
        "munmap_chunk(): ", "terminate called", "*** stack smashing", "*** buffer overflow",
    ];

    private readonly int _linesBefore = options.Value.LinesBefore;
    private readonly int _linesAfter = options.Value.LinesAfter;

    public FatalErrorText? Find(IEnumerable<string> lines)
    {
        var kept = new Queue<string>();
        string? headline = null;
        var after = 0;
        foreach (var line in lines)
        {
            if (headline is null)
            {
                if (_starts.Any(start => line.StartsWith(start, StringComparison.Ordinal)))
                    headline = line;
                else if (kept.Count == _linesBefore && !kept.TryDequeue(out _))
                    continue;
            }
            else if (++after >= _linesAfter)
            {
                kept.Enqueue("(cut here)");
                break;
            }
            kept.Enqueue(line);
        }
        return headline is null ? null : new FatalErrorText(headline, [.. kept]);
    }
}
