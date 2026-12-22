using System.Text;
using Microsoft.Extensions.Options;
using Sholto.App.Library.Rekordbox;
using Sholto.App.Browsing.Rekordbox;
using Sholto.Data.Library;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>Finding rekordbox songs in the library: exact path, then case, then file name and folders, then length.</summary>
public class RekordboxTrackMatcherTests
{
    private readonly RekordboxTrackMatcher _matcher = new(Options.Create(new RekordboxImportOptions()));

    private static TrackSummary Song(string path, int seconds = 180) =>
        new(path, "Title", "Artist", TimeSpan.FromSeconds(seconds)) { TrackId = Guid.NewGuid() };

    private static RekordboxTrack Rb(string location, int seconds = 180) =>
        new("1", location, "Title", "Artist", seconds, 0, [], []);

    [Fact]
    public void An_exact_path_matches()
    {
        var song = Song("/media/x/Music/a.mp3");

        var match = _matcher.Match([Rb("/media/x/Music/a.mp3")], [Song("/media/x/Other/b.mp3"), song]).Single();

        Assert.Equal(song.TrackId, match.TrackId);
        Assert.Equal(song.FilePath, match.FilePath);
    }

    [Fact]
    public void A_path_that_differs_only_in_case_matches()
    {
        var song = Song("/media/x/Music/A.mp3");

        var match = _matcher.Match([Rb("/media/x/music/a.MP3")], [song]).Single();

        Assert.Equal(song.TrackId, match.TrackId);
    }

    [Fact]
    public void A_windows_path_matches_the_song_with_the_most_equal_trailing_folders()
    {
        var house = Song("/media/x/Music/House/a.mp3");
        var other = Song("/media/x/Other/a.mp3");

        var match = _matcher.Match([Rb("C:/Users/dj/Music/House/a.mp3")], [other, house]).Single();

        Assert.Equal(house.TrackId, match.TrackId);
    }

    [Fact]
    public void Two_equally_good_candidates_are_split_by_length()
    {
        var short1 = Song("/m/One/a.mp3", 200);
        var long1 = Song("/m/Two/a.mp3", 300);

        var match = _matcher.Match([Rb("C:/Elsewhere/a.mp3", 301)], [short1, long1]).Single();

        Assert.Equal(long1.TrackId, match.TrackId);
    }

    [Fact]
    public void A_candidate_that_stays_ambiguous_is_not_found()
    {
        var match = _matcher.Match([Rb("C:/Elsewhere/a.mp3", 200)], [Song("/m/One/a.mp3", 200), Song("/m/Two/a.mp3", 201)]).Single();

        Assert.Null(match.TrackId);
        Assert.Equal("", match.FilePath);
    }

    [Fact]
    public void A_song_with_no_same_name_file_is_not_found() =>
        Assert.Null(_matcher.Match([Rb("C:/Music/zz.mp3")], [Song("/m/a.mp3")]).Single().TrackId);

    [Fact]
    public void A_decomposed_name_matches_a_composed_one()
    {
        var song = Song("/m/Caf\u00e9/Cr\u00e8me.mp3");
        var decomposed = "C:/Music/Caf\u00e9/Cr\u00e8me.mp3".Normalize(NormalizationForm.FormD);
        Assert.NotEqual(song.FilePath[3..], decomposed[9..]);

        var match = _matcher.Match([Rb(decomposed)], [song]).Single();

        Assert.Equal(song.TrackId, match.TrackId);
    }

    [Fact]
    public void Several_rekordbox_songs_may_match_one_library_song()
    {
        var song = Song("/m/a.mp3");

        var matches = _matcher.Match([Rb("/m/a.mp3"), Rb("D:/x/a.mp3")], [song]);

        Assert.All(matches, m => Assert.Equal(song.TrackId, m.TrackId));
    }

    [Fact]
    public void A_lone_same_name_file_in_another_folder_with_another_length_is_not_found()
    {
        var albumTrack = Song("/m/Some Album/01 Intro.mp3", 180);

        var match = _matcher.Match([Rb("C:/Promos/01 Intro.mp3", 412)], [albumTrack]).Single();

        Assert.Equal("", match.FilePath);
        Assert.Null(match.TrackId);
    }

    [Fact]
    public void A_lone_same_name_file_in_another_folder_with_the_same_length_matches()
    {
        var song = Song("/m/Moved/a.mp3", 300);

        var match = _matcher.Match([Rb("C:/Elsewhere/a.mp3", 301)], [song]).Single();

        Assert.Equal(song.TrackId, match.TrackId);
    }

    [Fact]
    public void A_lone_same_name_file_in_the_same_folder_matches_whatever_its_length()
    {
        var song = Song("/m/House/a.mp3", 180);

        var match = _matcher.Match([Rb("C:/Music/House/a.mp3", 412)], [song]).Single();

        Assert.Equal(song.TrackId, match.TrackId);
    }

    [Theory]
    [InlineData("CD1")]
    [InlineData("cd 2")]
    [InlineData("Disc 1")]
    [InlineData("Disk_02")]
    [InlineData("CD")]
    public void A_shared_disc_folder_proves_nothing_so_another_length_is_not_found(string disc)
    {
        var other = Song($"/m/Album B/{disc}/01 Intro.mp3", 180);

        var match = _matcher.Match([Rb($"C:/Music/Album A/{disc}/01 Intro.mp3", 412)], [other]).Single();

        Assert.Equal("", match.FilePath);
        Assert.Null(match.TrackId);
    }

    [Fact]
    public void A_shared_disc_folder_with_the_same_length_matches()
    {
        var song = Song("/m/Renamed Album/CD1/01 Intro.mp3", 412);

        var match = _matcher.Match([Rb("C:/Music/Album A/CD1/01 Intro.mp3", 411)], [song]).Single();

        Assert.Equal(song.TrackId, match.TrackId);
    }

    [Theory]
    [InlineData("Album A/CD1")]     // the album above the disc folder is shared too
    [InlineData("CD Singles")]      // starts like a disc folder, but is a name
    [InlineData("Discovery")]
    public void A_shared_folder_that_names_the_music_matches_whatever_the_length(string folder)
    {
        var song = Song($"/m/{folder}/01 Intro.mp3", 180);

        var match = _matcher.Match([Rb($"C:/Music/{folder}/01 Intro.mp3", 412)], [song]).Single();

        Assert.Equal(song.TrackId, match.TrackId);
    }
}
