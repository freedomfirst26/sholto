using System.Globalization;
using System.Text;
using Sholto.App.Library.Rekordbox;

namespace Sholto.App.Library.Tests.Rekordbox;

public class RekordboxCollectionFactoryTests
{
    private readonly RekordboxCollectionFactory _factory = new();

    private RekordboxCollection Read(string xml) => _factory.Create(new MemoryStream(Encoding.UTF8.GetBytes(xml)));

    private RekordboxCollection ReadTracks(string tracks) => Read($"""
        <?xml version="1.0" encoding="UTF-8"?>
        <DJ_PLAYLISTS Version="1.0.0">
          <PRODUCT Name="rekordbox" Version="6.8.5" Company="AlphaTheta"/>
          <COLLECTION Entries="1">
            {tracks}
          </COLLECTION>
        </DJ_PLAYLISTS>
        """);

    private string Location(string location) =>
        ReadTracks($"""<TRACK TrackID="1" Name="x" Location="{location}"/>""").Tracks.Single().Location;

    [Fact]
    public void A_windows_location_is_unescaped_with_its_drive_kept() =>
        Assert.Equal("C:/Users/dj/Music/A B/café.mp3", Location("file://localhost/C:/Users/dj/Music/A%20B/caf%C3%A9.mp3"));

    [Fact]
    public void A_macos_location_keeps_its_leading_slash() =>
        Assert.Equal("/Users/dj/Music/x.mp3", Location("file://localhost/Users/dj/Music/x.mp3"));

    [Fact]
    public void A_location_without_localhost_is_stripped_too() =>
        Assert.Equal("/Users/dj/Music/x.mp3", Location("file:///Users/dj/Music/x.mp3"));

    [Fact]
    public void Backslashes_become_forward_slashes() =>
        Assert.Equal("C:/Music/x.mp3", Location("file://localhost/C:%5CMusic%5Cx.mp3"));

    [Fact]
    public void A_decomposed_accent_comes_out_composed()
    {
        var location = Location("file://localhost/Users/dj/Music/cafe%CC%81.mp3");

        Assert.Equal("/Users/dj/Music/caf\u00e9.mp3", location);
        Assert.True(location.IsNormalized(NormalizationForm.FormC));
    }

    [Fact]
    public void A_track_without_a_location_is_skipped() =>
        Assert.Equal(["2"], ReadTracks("""
            <TRACK TrackID="1" Name="no file"/>
            <TRACK TrackID="2" Name="ok" Location="file://localhost/a.mp3"/>
            """).Tracks.Select(t => t.TrackId));

    [Fact]
    public void A_track_with_everything_reads_every_field()
    {
        var track = ReadTracks("""
            <TRACK TrackID="42" Name="Made Up Tune" Artist="Nobody" TotalTime="372" Rating="153"
                   Location="file://localhost/Users/dj/Music/made-up.mp3">
              <TEMPO Inizio="0.025" Bpm="128.00" Metro="4/4" Battito="1"/>
              <TEMPO Inizio="60.025" Bpm="130.50" Metro="4/4" Battito="3"/>
              <POSITION_MARK Name="Drop" Type="0" Start="64.025" Num="2" Red="40" Green="226" Blue="20"/>
              <POSITION_MARK Name="" Type="0" Start="32.025" Num="-1"/>
              <POSITION_MARK Name="Outro loop" Type="4" Start="300.025" End="307.525" Num="-1"/>
              <POSITION_MARK Name="" Type="3" Start="0.025" Num="-1"/>
              <POSITION_MARK Name="" Type="1" Start="0.000" End="2.000" Num="-1"/>
            </TRACK>
            """).Tracks.Single();

        Assert.Equal("42", track.TrackId);
        Assert.Equal("/Users/dj/Music/made-up.mp3", track.Location);
        Assert.Equal("Made Up Tune", track.Name);
        Assert.Equal("Nobody", track.Artist);
        Assert.Equal(372, track.TotalTimeSec);
        Assert.Equal(153, track.Rating);
        Assert.Equal(
            [new RekordboxTempo(0.025, 128, "4/4", 1), new RekordboxTempo(60.025, 130.5, "4/4", 3)],
            track.Tempos);
        Assert.Equal(
            [
                new RekordboxMark(RekordboxMarkType.Cue, 2, 64.025, null, "Drop", new RekordboxRgb(40, 226, 20)),
                new RekordboxMark(RekordboxMarkType.Cue, -1, 32.025, null, null, null),
                new RekordboxMark(RekordboxMarkType.Loop, -1, 300.025, 307.525, "Outro loop", null),
                new RekordboxMark(RekordboxMarkType.Load, -1, 0.025, null, null, null),
                new RekordboxMark(RekordboxMarkType.FadeIn, -1, 0, null, null, null),
            ],
            track.Marks);
    }

    [Fact]
    public void A_mark_without_a_parsable_start_is_skipped() =>
        Assert.Equal([10.0], ReadTracks("""
            <TRACK TrackID="1" Location="file://localhost/a.mp3">
              <POSITION_MARK Type="0" Num="0"/>
              <POSITION_MARK Type="0" Start="abc" Num="1"/>
              <POSITION_MARK Type="0" Start="10" Num="2"/>
            </TRACK>
            """).Tracks.Single().Marks.Select(m => m.StartSec));

    [Fact]
    public void A_colour_needs_all_three_channels() =>
        Assert.Null(ReadTracks("""
            <TRACK TrackID="1" Location="file://localhost/a.mp3">
              <POSITION_MARK Type="0" Start="1" Num="0" Red="255" Green="0"/>
            </TRACK>
            """).Tracks.Single().Marks.Single().Colour);

    [Fact]
    public void Missing_or_unparsable_numbers_give_defaults()
    {
        var track = ReadTracks("""
            <TRACK TrackID="1" Location="file://localhost/a.mp3" TotalTime="long" >
              <TEMPO Bpm="fast"/>
            </TRACK>
            """).Tracks.Single();

        Assert.Equal(0, track.TotalTimeSec);
        Assert.Equal(0, track.Rating);
        Assert.Equal(new RekordboxTempo(0, 0, "", 0), track.Tempos.Single());
    }

    [Fact]
    public void Numbers_parse_with_the_invariant_culture()
    {
        var saved = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var tempo = ReadTracks("""
                <TRACK TrackID="1" Location="file://localhost/a.mp3"><TEMPO Inizio="0.5" Bpm="128.00" Metro="4/4" Battito="1"/></TRACK>
                """).Tracks.Single().Tempos.Single();

            Assert.Equal(128, tempo.Bpm);
            Assert.Equal(0.5, tempo.InizioSec);
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Fact]
    public void Playlists_keep_their_folders_and_resolve_both_key_types()
    {
        var collection = Read("""
            <?xml version="1.0" encoding="UTF-8"?>
            <DJ_PLAYLISTS Version="1.0.0">
              <PRODUCT Name="rekordbox"/>
              <COLLECTION Entries="3">
                <TRACK TrackID="11" Name="a" Location="file://localhost/C:/Music/a.mp3"/>
                <TRACK TrackID="12" Name="b" Location="file://localhost/C:/Music/b%20c.mp3"/>
                <TRACK TrackID="13" Name="c" Location="file://localhost/C:/Music/c.mp3"/>
              </COLLECTION>
              <PLAYLISTS>
                <NODE Type="0" Name="ROOT" Count="3">
                  <NODE Type="0" Name="Techno" Count="2">
                    <NODE Name="Peak" Type="1" KeyType="0" Entries="3">
                      <TRACK Key="13"/>
                      <TRACK Key="11"/>
                      <TRACK Key="99"/>
                    </NODE>
                    <NODE Type="0" Name="Empty" Count="0"/>
                  </NODE>
                  <NODE Name="By path" Type="1" KeyType="1" Entries="2">
                    <TRACK Key="file://localhost/C:/Music/b%20c.mp3"/>
                    <TRACK Key="file://localhost/C:/Music/missing.mp3"/>
                    <TRACK Key="file://localhost/C:/Music/a.mp3"/>
                  </NODE>
                </NODE>
              </PLAYLISTS>
            </DJ_PLAYLISTS>
            """);

        Assert.Collection(collection.Playlists,
            peak =>
            {
                Assert.Equal(["Techno"], peak.FolderPath);
                Assert.Equal("Peak", peak.Name);
                Assert.Equal(["13", "11"], peak.TrackIds);
            },
            byPath =>
            {
                Assert.Empty(byPath.FolderPath);
                Assert.Equal("By path", byPath.Name);
                Assert.Equal(["12", "11"], byPath.TrackIds);
            });
        Assert.Equal(3, collection.Tracks.Count);
    }

    [Theory]
    [InlineData("<foo/>")]
    [InlineData("<DJ_PLAYLISTS><COLLECTION><TRACK TrackID=\"1\" Location=\"file://localhost/a.mp3\">")]
    [InlineData("this is not xml")]
    [InlineData("")]
    public void Something_that_is_not_a_collection_is_refused(string xml)
    {
        var e = Assert.Throws<RekordboxFormatException>(() => Read(xml));
        Assert.Equal("This file is not a rekordbox collection. In rekordbox use File ▸ Export Collection in xml format.", e.Message);
    }

    [Fact]
    public void A_doctype_is_refused_so_no_entity_is_expanded() =>
        Assert.Throws<RekordboxFormatException>(() => Read("""
            <?xml version="1.0"?>
            <!DOCTYPE DJ_PLAYLISTS [<!ENTITY a "aaaaaaaaaa"><!ENTITY b "&a;&a;&a;&a;&a;">]>
            <DJ_PLAYLISTS><COLLECTION><TRACK TrackID="1" Name="&b;" Location="file://localhost/a.mp3"/></COLLECTION></DJ_PLAYLISTS>
            """));
}
