namespace Sholto.Data.SetLists;

/// <summary>How a write to a set list ended. <see cref="Stale"/>: the set changed since the revision the write named.</summary>
public enum SetListWriteResult { Saved, Deleted, NameTaken, Stale, NotFound, Invalid, NotReady, Failed }
