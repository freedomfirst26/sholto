namespace Sholto.App.Library.Rekordbox;

/// <summary>The file is not a readable rekordbox XML collection (wrong root, malformed XML, or a DOCTYPE).</summary>
public sealed class RekordboxFormatException : Exception
{
    private const string NotACollection =
        "This file is not a rekordbox collection. In rekordbox use File ▸ Export Collection in xml format.";

    public RekordboxFormatException() : base(NotACollection) { }

    public RekordboxFormatException(Exception inner) : base(NotACollection, inner) { }
}
