using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Library.Import;
using Sholto.App.Library.Rekordbox;
using Sholto.App.Browsing.Rekordbox;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>Each kind of rekordbox mark lands where the import plan says.</summary>
public class TrackImportFactoryTests
{
    private static readonly Guid Id = Guid.NewGuid();
    private static readonly RekordboxRgb Blue = new(0, 0, 255);

    private readonly TrackImportFactory _factory = new(
        new RekordboxCueColours(), new ImportedGridFactory(Options.Create(new RekordboxImportOptions())),
        Options.Create(new HotCueOptions()), Options.Create(new MemoryCueOptions()));

    private TrackImport Import(params RekordboxMark[] marks) => Import([], marks);

    private TrackImport Import(IReadOnlyList<RekordboxTempo> tempos, params RekordboxMark[] marks) =>
        _factory.Create(new RekordboxTrack("1", "/m/a.mp3", "A", "B", 180, 0, tempos, marks), Id);

    [Theory]
    [InlineData(RekordboxMarkType.Cue)]
    [InlineData(RekordboxMarkType.Loop)]
    public void A_pad_cue_or_loop_becomes_a_hot_cue_on_that_pad_at_its_start(RekordboxMarkType type)
    {
        var import = Import(new RekordboxMark(type, 3, 12.5, type == RekordboxMarkType.Loop ? 14.5 : null, "Drop", Blue));

        Assert.Equal(Id, import.TrackId);
        Assert.Equal([new HotCue(3, 12.5, CueColour.Blue, "Drop")], import.HotCues);
        Assert.Empty(import.Points);
    }

    [Fact]
    public void A_hot_cue_with_no_colour_takes_the_hot_cue_default() =>
        Assert.Equal(new HotCueOptions().DefaultColour, Import(new RekordboxMark(RekordboxMarkType.Cue, 0, 1, null, null, null)).HotCues.Single().Colour);

    [Fact]
    public void A_memory_cue_keeps_its_name_and_colour()
    {
        var point = Import(new RekordboxMark(RekordboxMarkType.Cue, -1, 30, null, "Break", Blue)).Points.Single();

        Assert.Equal(new ImportedPoint(30, null, CueColour.Blue, "Break"), point);
    }

    [Fact]
    public void A_memory_cue_with_no_colour_takes_the_memory_cue_default() =>
        Assert.Equal(new MemoryCueOptions().DefaultCueColour,
            Import(new RekordboxMark(RekordboxMarkType.Cue, -1, 30, null, null, null)).Points.Single().Colour);

    [Fact]
    public void A_memory_loop_becomes_a_saved_loop_with_the_loop_default_colour()
    {
        var point = Import(new RekordboxMark(RekordboxMarkType.Loop, -1, 40, 44, "Vox", null)).Points.Single();

        Assert.Equal(new ImportedPoint(40, 44, new MemoryCueOptions().DefaultLoopColour, "Vox"), point);
    }

    [Fact]
    public void A_memory_loop_that_ends_at_or_before_its_start_is_skipped() =>
        Assert.Empty(Import(new RekordboxMark(RekordboxMarkType.Loop, -1, 40, 40, null, null),
            new RekordboxMark(RekordboxMarkType.Loop, -1, 40, null, null, null)).Points);

    [Fact]
    public void The_first_load_cue_becomes_the_cue_point() =>
        Assert.Equal(2.25, Import(new RekordboxMark(RekordboxMarkType.Load, -1, 2.25, null, null, null),
            new RekordboxMark(RekordboxMarkType.Load, -1, 9, null, null, null)).CuePointSec);

    [Fact]
    public void Fades_and_other_pads_are_skipped()
    {
        var import = Import(
            new RekordboxMark(RekordboxMarkType.FadeIn, -1, 1, null, null, null),
            new RekordboxMark(RekordboxMarkType.FadeOut, -1, 170, null, null, null),
            new RekordboxMark(RekordboxMarkType.Cue, 8, 5, null, null, null),
            new RekordboxMark(RekordboxMarkType.Cue, -2, 5, null, null, null));

        Assert.Empty(import.HotCues);
        Assert.Empty(import.Points);
        Assert.Null(import.CuePointSec);
    }

    [Fact]
    public void A_steady_grid_comes_across_and_a_varying_one_does_not()
    {
        var steady = Import([new RekordboxTempo(0.5, 120, "4/4", 1)]);
        var varying = Import([new RekordboxTempo(0, 120, "4/4", 1), new RekordboxTempo(30, 125, "4/4", 1)]);

        Assert.Equal((120.0, 0.5), (steady.GridBpm!.Value, steady.GridDownbeatSec!.Value));
        Assert.Null(varying.GridBpm);
        Assert.Null(varying.GridDownbeatSec);
    }
}
