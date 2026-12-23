using Microsoft.Extensions.Options;
using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListEditor"/>
/// <remarks>Not written yet: every edit is refused.</remarks>
public sealed class SetListEditor(IJoinCheck joins, IOptions<SetListOptions> options) : ISetListEditor
{
    private const string NotReady = "set lists are not ready";

    private readonly IJoinCheck _joins = joins;
    private readonly SetListOptions _options = options.Value;

    public SetEditOutcome Save(StoredSetList? current, SaveSetList command, DateTime now) => new(null, NotReady);

    public SetEditOutcome Join(StoredSetList current, SetJoins command, IReadOnlyDictionary<Guid, SongProfile> songs, DateTime now) =>
        new(null, NotReady);
}
