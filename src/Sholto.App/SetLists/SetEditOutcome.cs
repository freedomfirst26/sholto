using Sholto.App.Library.SetLists;

namespace Sholto.App.SetLists;

/// <summary>The set an edit would save, or null and what was wrong with the edit.</summary>
public sealed record SetEditOutcome(StoredSetList? Next, string Problem);
