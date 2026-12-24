using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Host.Tests.SetLists;

/// <summary>Answers that there is no window.</summary>
internal sealed class NoPicture : IQueryHandler<CaptureMainWindow, Task<WindowPicture?>>
{
    public Task<WindowPicture?> Handle(in CaptureMainWindow query) => Task.FromResult<WindowPicture?>(null);
}
