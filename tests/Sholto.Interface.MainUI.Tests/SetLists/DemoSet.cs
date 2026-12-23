using Sholto.Data.Library;
using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>Builds sets of made-up songs: "Song 1", "Song 2"… at 120, 121… BPM.</summary>
internal sealed class DemoSet
{
    /// <summary>A set with one song more than there are <paramref name="joins"/>.</summary>
    public SetListDetail With(string name, params JoinState[] joins)
    {
        var songs = Enumerable.Range(1, joins.Length + 1).Select(Song).ToArray();
        var ids = songs.Select(_ => Guid.NewGuid()).ToArray();
        return new SetListDetail(Guid.NewGuid(), name, 1, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc),
            songs.Select((song, i) => new SetSong(ids[i], song, i < joins.Length ? new SetJoin(ids[i], ids[i + 1], joins[i]) { LengthBars = joins[i] == JoinState.Unplanned ? 0 : 16 } : null)).ToArray(),
            PlayedSeconds: 2530, SeparatedJoins: 0);
    }

    public SongProfile Song(int number) => new(Guid.NewGuid(), SongProfileState.Ready)
    {
        FilePath = $"/music/song{number}.mp3", Title = $"Song {number}", Artist = "Artist", Bpm = 119 + number, DurationSec = 342,
        Key = new KeyRef(9, false),
    };
}
