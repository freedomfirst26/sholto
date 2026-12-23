using Microsoft.Extensions.Options;
using Sholto.App.Browsing;
using Sholto.Data.Logging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISongProfileReader"/>
/// <remarks>Not written yet: it knows no song.</remarks>
public sealed class SongProfileReader(ILibrarySession library, ISetListStoreHolder stores, IAdjustedAnalysisReader analyses,
    ISongProfileFactory profiles, IOptions<SetListOptions> options, ILog log) : ISongProfileReader
{
    private readonly ILibrarySession _library = library;
    private readonly ISetListStoreHolder _stores = stores;
    private readonly IAdjustedAnalysisReader _analyses = analyses;
    private readonly ISongProfileFactory _profiles = profiles;
    private readonly SetListOptions _options = options.Value;
    private readonly ILog _log = log;

    public Task<IReadOnlyList<SongProfile>> ReadAsync(IReadOnlyList<Guid> trackIds) => Task.FromResult<IReadOnlyList<SongProfile>>([]);
}
