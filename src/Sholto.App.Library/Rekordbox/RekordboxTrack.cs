namespace Sholto.App.Library.Rekordbox;

/// <summary>One <c>COLLECTION/TRACK</c> of a rekordbox XML export. <see cref="Location"/> is decoded: no
/// <c>file://</c> prefix, unescaped, forward slashes, a Windows drive as <c>C:/…</c>, Unicode NFC.
/// <see cref="Rating"/> is rekordbox's 0-255 value.</summary>
public sealed record RekordboxTrack(
    string TrackId,
    string Location,
    string Name,
    string Artist,
    int TotalTimeSec,
    int Rating,
    IReadOnlyList<RekordboxTempo> Tempos,
    IReadOnlyList<RekordboxMark> Marks);
