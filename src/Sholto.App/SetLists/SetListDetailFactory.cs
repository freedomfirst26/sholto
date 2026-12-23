using Microsoft.Extensions.Options;
using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListDetailFactory"/>
/// <remarks>Not written yet: the set comes back without its songs.</remarks>
public sealed class SetListDetailFactory(IJoinCheck joins, IOptions<SetListOptions> options) : ISetListDetailFactory
{
    private readonly IJoinCheck _joins = joins;
    private readonly SetListOptions _options = options.Value;

    public SetListDetail Create(StoredSetList set, IReadOnlyDictionary<Guid, SongProfile> songs) =>
        new(set.Id, set.Name, set.Revision, set.UpdatedAt, [], 0, 0);
}
