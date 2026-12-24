using Sholto.Data.Transitions;

namespace Sholto.Data.SetLists;

/// <summary>A join about to be saved, from the song at <paramref name="FromEntryId"/> to the one after it.
/// <paramref name="Clear"/> removes the join and ignores the rest.</summary>
public sealed record SetJoinDraft(Guid FromEntryId, bool Clear, int FromBar, int ToBar, TransitionSettings Settings, string Note);
