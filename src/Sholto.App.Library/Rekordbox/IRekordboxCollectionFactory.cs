namespace Sholto.App.Library.Rekordbox;

/// <summary>Reads a rekordbox XML export (File ▸ Export Collection in xml format).</summary>
public interface IRekordboxCollectionFactory
{
    /// <summary>Streams <paramref name="xml"/> into a <see cref="RekordboxCollection"/>.</summary>
    /// <exception cref="RekordboxFormatException">The file is not a rekordbox collection, is malformed, or has a DOCTYPE.</exception>
    RekordboxCollection Create(Stream xml);
}
