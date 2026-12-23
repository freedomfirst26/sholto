using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.Harness.Ui;

/// <summary>Made-up waveforms for the made-up songs of <see cref="DemoSetLists"/>: a kick on each beat, as loud as the
/// section it is in. The same song always looks the same.</summary>
public sealed class DemoSongOverviews : IQueryHandler<GetSongOverview, Task<SongOverview?>>
{
    private const int BeatsPerBar = 4;

    private readonly Dictionary<Guid, SongProfile> _songs = [];

    public void Add(SongProfile song) => _songs[song.TrackId] = song;

    public Task<SongOverview?> Handle(in GetSongOverview query) =>
        Task.FromResult(_songs.TryGetValue(query.TrackId, out var song) && song.TotalBars > 0 ? Draw(song, query.Columns) : null);

    private SongOverview Draw(SongProfile song, int columns)
    {
        var random = new Random(song.Title.Length * 31 + song.TotalBars);
        var (low, mid, high) = (new float[columns], new float[columns], new float[columns]);
        for (var i = 0; i < columns; i++)
        {
            var bar = ((i + 0.5) / columns * song.DurationSec - song.FirstDownbeatSec) / song.BarPeriodSec;
            var section = song.Sections.LastOrDefault(s => s.StartBar <= bar) ?? song.Sections[0];
            var beat = bar * BeatsPerBar - Math.Floor(bar * BeatsPerBar);
            var energy = section.Energy / 10.0;
            var kick = section.Kind == DeckSectionKind.Breakdown ? 0.1 : energy * Math.Exp(-beat * 1.2);
            low[i] = (float)(kick * (0.85 + 0.15 * random.NextDouble()));
            mid[i] = (float)((section.Kind == DeckSectionKind.Breakdown ? 0.4 : 0.45 * energy) * (0.7 + 0.3 * random.NextDouble()));
            high[i] = (float)(0.2 * energy * (0.5 + 0.5 * random.NextDouble()));
        }
        return new SongOverview(low, mid, high);
    }
}
