namespace Sholto.App.Library.SetLists;

/// <summary>How a save or delete ended. <see cref="Stale"/>: the stored revision is not the expected one.</summary>
public enum SetListSaveOutcome { Saved, NameTaken, Stale, NotFound, UnknownSong }
