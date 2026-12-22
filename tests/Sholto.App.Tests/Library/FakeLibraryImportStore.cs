using Sholto.App.Library.Import;

namespace Sholto.App.Tests.Library;

/// <summary>An import store that writes nothing and reports nothing written.</summary>
internal sealed class FakeLibraryImportStore : ILibraryImportStore
{
    public Task<TrackImportOutcome> ApplyTracksAsync(IReadOnlyList<TrackImport> tracks, double samePointToleranceSec) =>
        Task.FromResult(new TrackImportOutcome(0, 0, 0, 0, 0));

    public Task<CrateImportOutcome> ApplyCratesAsync(IReadOnlyList<CrateImport> crates) =>
        Task.FromResult(new CrateImportOutcome(0, 0, 0));
}
