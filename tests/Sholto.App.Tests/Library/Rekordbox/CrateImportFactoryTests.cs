using Sholto.App.Library.Rekordbox;
using Sholto.App.Browsing.Rekordbox;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>rekordbox playlists become crates of matched songs.</summary>
public class CrateImportFactoryTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private readonly CrateImportFactory _factory = new();

    private static Guid? IdOf(string trackId) => trackId switch { "1" => A, "2" => B, _ => null };

    [Fact]
    public void A_playlist_in_a_folder_is_named_folder_slash_playlist_with_whitespace_collapsed()
    {
        var crate = _factory.Create([new RekordboxPlaylist([" Techno ", "Sets"], "Peak  Time", ["1"])], IdOf).Single();

        Assert.Equal("Techno / Sets / Peak Time", crate.Name);
        Assert.Equal([A], crate.TrackIds);
    }

    [Fact]
    public void A_playlist_named_all_tracks_is_renamed() =>
        Assert.Equal("All Tracks (rekordbox)", _factory.Create([new RekordboxPlaylist([], "all tracks", ["1"])], IdOf).Single().Name);

    [Fact]
    public void A_playlist_with_no_matched_songs_is_skipped() =>
        Assert.Empty(_factory.Create([new RekordboxPlaylist([], "Gone", ["9", "8"]), new RekordboxPlaylist([], "Empty", [])], IdOf));

    [Fact]
    public void Songs_are_de_duplicated_in_playlist_order_and_unmatched_ones_dropped()
    {
        var crate = _factory.Create([new RekordboxPlaylist([], "Mix", ["2", "9", "1", "2"])], IdOf).Single();

        Assert.Equal([B, A], crate.TrackIds);
    }
}
