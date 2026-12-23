using Sholto.App.Glance;
using Sholto.App.Library.Crates;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>A crate membership cache that counts its invalidations and holds no crates.</summary>
internal sealed class CountingCrateMembershipCache : ICrateMembershipCache
{
    public int Invalidations { get; private set; }

    public Task<CrateMembership> CurrentAsync() =>
        Task.FromResult(new CrateMembership(new Dictionary<int, IReadOnlySet<Guid>>(), null));

    public void Invalidate() => Invalidations++;
}
