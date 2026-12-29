using Sholto.Interface.Mcp.ScreenTools;

namespace Sholto.Interface.Mcp.Tests.ScreenTools;

/// <summary>Keeps what it is given in memory; throws <see cref="Fault"/> when set.</summary>
public sealed class RecordingScreenshotStore : IScreenshotStore
{
    public List<byte[]> Saved { get; } = [];

    public Exception? Fault { get; set; }

    public string Save(ReadOnlyMemory<byte> png)
    {
        if (Fault is not null) throw Fault;
        Saved.Add(png.ToArray());
        return "/shots/1.png";
    }
}
