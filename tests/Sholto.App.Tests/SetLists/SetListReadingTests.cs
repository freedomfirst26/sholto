using Sholto.App.Library.SetLists;
using Sholto.App.SetLists;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.SetLists;
using Xunit;

namespace Sholto.App.Tests.SetLists;

/// <summary>The reader and the queries over it, from a caller that is not on the app thread.</summary>
public class SetListReadingTests
{
    private readonly HarbourFriday _set = new();
    private readonly SingleThreadAppThread _appThread = new();
    private readonly SetListStoreHolder _stores = new();
    private readonly FixedSongProfileReader _songs;
    private readonly SetListReader _reader;
    private readonly SetListQueries _queries;

    public SetListReadingTests()
    {
        _songs = new FixedSongProfileReader(_appThread, _set.PressureSystems, _set.LowTide);
        _reader = new SetListReader(_stores, _songs, _set.Details(), _appThread);
        _queries = new SetListQueries(_stores, _reader, _songs, new FixedSongOverviewReader());
    }

    private StoredSetList Attach()
    {
        var set = _set.Set([_set.PressureSystems, _set.LowTide, _set.PressureSystems],
            _set.Join(0, _set.PressureSystems, _set.LowTide, 152, 16));
        _stores.Attach(new SetListStores(new OneSetStore(set), new EmptyVocalDetectionStore(), null!, null!, null!));
        return set;
    }

    [Fact]
    public async Task A_set_is_read_with_each_song_asked_for_once_on_the_app_thread()
    {
        var set = Attach();

        var detail = await _reader.ReadAsync(set.Id);

        Assert.Equal(["Pressure Systems", "Low Tide", "Pressure Systems"], detail!.Songs.Select(song => song.Song.Title));
        Assert.Equal(JoinState.Ready, detail.Songs[0].ToNext!.State);
        var (trackIds, onAppThread) = Assert.Single(_songs.Asked);
        Assert.Equal([_set.PressureSystems.TrackId, _set.LowTide.TrackId], trackIds);
        Assert.True(onAppThread);
    }

    [Fact]
    public async Task There_is_no_set_with_another_id_or_before_the_database_opens()
    {
        Assert.Null(await _reader.ReadAsync(Guid.NewGuid()));
        Assert.Empty(await _queries.Handle(new GetSetLists()));
        Attach();
        Assert.Null(await _reader.ReadAsync(Guid.NewGuid()));
        Assert.Empty(_songs.Asked);
    }

    [Fact]
    public async Task Each_query_reaches_its_reader()
    {
        var set = Attach();

        Assert.Equal(set.Id, Assert.Single(await _queries.Handle(new GetSetLists())).Id);
        Assert.Equal(3, (await _queries.Handle(new GetSetList(set.Id)))!.Songs.Count);
        Assert.Equal([_set.LowTide], await _queries.Handle(new GetSongProfiles([_set.LowTide.TrackId])));
        Assert.Equal(40, (await _queries.Handle(new GetSongOverview(_set.LowTide.TrackId, 40)))!.Low.Length);
    }
}
