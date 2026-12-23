namespace Sholto.Interface.Mcp.ScreenTools;

/// <summary>Keeps the newest screenshots on disk.</summary>
public interface IScreenshotStore
{
    /// <summary>Writes the PNG to a new file, deletes the oldest ones over the limit and returns the new file's full path.
    /// Any thread but the app thread: it touches the disk.</summary>
    string Save(ReadOnlyMemory<byte> png);
}
