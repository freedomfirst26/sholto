namespace Sholto.Interface.Mcp.ScreenTools;

/// <summary>A saved picture of the window: its file and its size in pixels.</summary>
internal sealed record Screenshot(string Path, int Width, int Height);
