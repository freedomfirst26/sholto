using Microsoft.Extensions.Options;
using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="IJoinCheck"/>
/// <remarks>Not written yet: every saved join needs analysis and no draft may be saved.</remarks>
public sealed class JoinCheck(IOptions<SetListOptions> options) : IJoinCheck
{
    private readonly SetListOptions _options = options.Value;

    public JoinReading Read(StoredSetJoin join, SongProfile from, SongProfile to) => new(join.FromBar, join.ToBar, JoinState.NeedsAnalysis);

    public string? Problem(SetJoinDraft draft, SongProfile from, SongProfile to) => "set lists are not ready";
}
