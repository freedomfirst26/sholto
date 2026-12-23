using Sholto.Data.Messaging;

namespace Sholto.Data.Surface;

/// <summary>A picture of Sholto's own main window as it is drawn now, never of the desktop behind or over it. Answered by
/// the window's interface, not the App; null when there is no window to draw.</summary>
public readonly record struct CaptureMainWindow : IQuery<Task<WindowPicture?>>;
