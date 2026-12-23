namespace Sholto.Data.SetLists;

/// <summary>Whether a song's analysis can be read, and if not, why. <see cref="Unknown"/>: no such song in the library.</summary>
public enum SongProfileState { Ready, Analyzing, NeedsAnalysis, Failed, FileMissing, Unknown }
