using Sholto.App.Browsing;

namespace Sholto.App.Decks;

public static class LoadedTrackIdExtensions
{
    public static Guid LoadedTrackId(this ILibrarySession library, IDeckSession session) =>
        session.LoadedTrack is { } track ? library.TrackIdFor(track.FilePath) : Guid.Empty;
}
