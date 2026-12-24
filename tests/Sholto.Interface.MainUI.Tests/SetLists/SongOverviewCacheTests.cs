using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>A song is asked for once and drawn once per look.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class SongOverviewCacheTests
{
    private readonly OverviewRig _rig = new();
    private readonly SongProfile _song = new WorkedExampleSong().Create();

    [Fact]
    public void The_picture_comes_once_the_song_has_been_read_and_drawn()
    {
        Assert.Null(_rig.Cache.Picture(_rig.Look(_song)));
        Finish();

        Assert.Equal([_song.TrackId], _rig.Ready);
        Assert.Equal(new Avalonia.PixelSize(742, 33), _rig.Cache.Picture(_rig.Look(_song))!.PixelSize);
    }

    [Fact]
    public void Asking_again_for_the_same_look_draws_and_allocates_nothing()
    {
        var look = _rig.Look(_song);
        _rig.Cache.Picture(look);
        Finish();
        var picture = _rig.Cache.Picture(look);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) _rig.Cache.Picture(look);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        // A row scrolled out and back brings an equal look of its own.
        Assert.Same(picture, _rig.Cache.Picture(_rig.Look(_song)));
        Assert.Equal((1, 1), (_rig.Asked, _rig.Painted));
    }

    [Fact]
    public void A_new_size_is_drawn_from_the_same_answer_with_the_old_picture_meanwhile()
    {
        _rig.Cache.Picture(_rig.Look(_song));
        Finish();

        Assert.Equal(742, _rig.Cache.Picture(_rig.Look(_song, 500))!.PixelSize.Width);
        _rig.RunNext();

        Assert.Equal(500, _rig.Cache.Picture(_rig.Look(_song, 500))!.PixelSize.Width);
        Assert.Equal((1, 2), (_rig.Asked, _rig.Painted));
    }

    [Fact]
    public void A_look_wanted_while_another_is_drawn_comes_after_it_and_the_late_one_is_dropped()
    {
        _rig.Cache.Picture(_rig.Look(_song));
        _rig.RunNext();                               // the answer; 742 is being drawn
        _rig.Cache.Picture(_rig.Look(_song, 600));
        _rig.Cache.Picture(_rig.Look(_song, 500));

        _rig.RunNext();
        Assert.Empty(_rig.Ready);
        _rig.RunNext();

        Assert.Equal(500, _rig.Cache.Picture(_rig.Look(_song, 500))!.PixelSize.Width);
        Assert.Equal(2, _rig.Painted);
    }

    [Fact]
    public void A_song_analysed_again_is_read_again()
    {
        _rig.Cache.Picture(_rig.Look(_song));
        Finish();

        _rig.Cache.Picture(_rig.Look(_song with { FirstDownbeatSec = 0.5 }));
        Finish();

        Assert.Equal((2, 2), (_rig.Asked, _rig.Painted));
    }

    [Fact]
    public void A_song_no_longer_in_the_set_is_forgotten()
    {
        _rig.Cache.Picture(_rig.Look(_song));
        Finish();

        _rig.Cache.KeepOnly([_song.TrackId]);
        Assert.NotNull(_rig.Cache.Picture(_rig.Look(_song)));
        _rig.Cache.KeepOnly([]);
        Assert.Null(_rig.Cache.Picture(_rig.Look(_song)));
    }

    /// <summary>The answer, then the picture.</summary>
    private void Finish()
    {
        _rig.RunNext();
        _rig.RunNext();
    }
}
