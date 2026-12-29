using Sholto.Host.Crash;

namespace Sholto.Host.Tests.Crash;

/// <summary>Counts the mirrors started, and fails when told to.</summary>
internal sealed class RecordingErrorMirror(bool fails = false) : IErrorOutputMirror
{
    private readonly bool _fails = fails;

    public int Started { get; private set; }

    public void Start(string path, long skipBytes)
    {
        Started++;
        if (_fails)
            throw new IOException("no shell");
    }
}
