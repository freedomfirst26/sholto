using Sholto.App.Library.Markers;

namespace Sholto.App.Tests.Library;

/// <summary>Records each remap's track; moves nothing.</summary>
internal sealed class FakeMarkerGridStore : IMarkerGridStore
{
    public List<Guid> Remapped { get; } = [];

    public Task RemapAsync(Guid trackId, Func<double, double> map, Func<double, double, double> mapEnd)
    {
        Remapped.Add(trackId);
        return Task.CompletedTask;
    }
}
