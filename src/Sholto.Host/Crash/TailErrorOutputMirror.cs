using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Options;

namespace Sholto.Host.Crash;

/// <summary>See <see cref="IErrorOutputMirror"/>: a <c>tail</c> that follows the file, in its own session so that Ctrl+C
/// in the terminal does not stop it before Sholto's last words are shown. It is a separate process because one of our
/// own threads would die with us; it ends by itself once Sholto is gone. The capture never depends on it.</summary>
public sealed class TailErrorOutputMirror(int processId, IOptions<ErrorCaptureOptions> options) : IErrorOutputMirror
{
    // $1 process, $2 seconds between checks, $3 first byte, $4 file. tail writes to its standard output, so that is
    // pointed at the error output it inherits; its own complaints are of no use to anybody.
    private const string Script = "exec setsid tail -s \"$2\" --pid=\"$1\" -c \"+$3\" -f \"$4\" >&2 2>/dev/null";

    private readonly int _processId = processId;
    private readonly double _checkSeconds = options.Value.MirrorCheckSeconds;

    public void Start(string path, long skipBytes)
    {
        var start = new ProcessStartInfo("/bin/sh") { UseShellExecute = false };
        string[] arguments =
        [
            "-c", Script, "sh",
            _processId.ToString(CultureInfo.InvariantCulture),
            _checkSeconds.ToString(CultureInfo.InvariantCulture),
            (skipBytes + 1).ToString(CultureInfo.InvariantCulture),
            path,
        ];
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start);
    }
}
