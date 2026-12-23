using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.Minimap;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <inheritdoc cref="ISongOverviewCache"/>
public sealed class SongOverviewCache(IQueryAsker asker, ISetSongStripPainter painter, ILog log) : ISongOverviewCache
{
    // One overview serves every width: wider than a strip is in device pixels, so a resize only draws again.
    private const int OverviewColumns = 2048;

    private readonly IQueryAsker _asker = asker;
    private readonly ISetSongStripPainter _painter = painter;
    private readonly ILog _log = log;
    private readonly Dictionary<Guid, Entry> _entries = [];

    public event Action<Guid>? PictureReady;

    /// <summary>How an answer or a finished picture gets back to the UI thread; a test can run it itself.</summary>
    internal Action<Action> Post { get; set; } = work => Dispatcher.UIThread.Post(work);

    public WriteableBitmap? Picture(SetSongStripLook look)
    {
        if (!_entries.TryGetValue(look.Song.TrackId, out var entry)) _entries[look.Song.TrackId] = entry = new Entry();
        if (entry.Wanted == look) return entry.Picture;

        bool newSong = entry.Wanted?.Song != look.Song;   // another song, or the same one analysed again
        entry.Wanted = look;
        if (newSong)
        {
            entry.HasAnswer = false;
            _ = AskAsync(entry, look.Song);
        }
        else
        {
            Draw(entry);
        }
        return entry.Picture;
    }

    public void KeepOnly(IEnumerable<Guid> trackIds)
    {
        var kept = trackIds.ToHashSet();
        foreach (var id in _entries.Keys.Where(id => !kept.Contains(id)).ToArray()) _entries.Remove(id);
    }

    private async Task AskAsync(Entry entry, SongProfile song)
    {
        SongOverview? overview = null;
        try
        {
            overview = await _asker.Ask<GetSongOverview, Task<SongOverview?>>(new GetSongOverview(song.TrackId, OverviewColumns)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.Error($"the overview of {song.Title} could not be read: {ex.Message}");
        }
        Post(() =>
        {
            if (entry.Wanted?.Song != song) return;   // asked again since
            entry.Overview = overview;
            entry.HasAnswer = true;
            Draw(entry);
        });
    }

    /// <summary>One drawing at a time per song; what was wanted meanwhile is drawn after it.</summary>
    private void Draw(Entry entry)
    {
        if (!entry.HasAnswer || entry.IsDrawing || entry.Wanted is not { } look) return;
        entry.IsDrawing = true;
        var overview = entry.Overview;
        Task.Run(() =>
        {
            WriteableBitmap? picture = null;
            try
            {
                using var image = _painter.Paint(look, overview);
                picture = image?.ToBitmap();
            }
            catch (Exception ex)
            {
                _log.Error($"the strip of {look.Song.Title} could not be drawn: {ex.Message}");
            }
            Post(() => Finish(entry, look, picture));
        });
    }

    private void Finish(Entry entry, SetSongStripLook look, WriteableBitmap? picture)
    {
        entry.IsDrawing = false;
        if (entry.Wanted != look)
        {
            Draw(entry);
            return;
        }
        // The one it replaces is left to the collector: the render thread may still hold it.
        entry.Picture = picture;
        PictureReady?.Invoke(look.Song.TrackId);
    }

    /// <summary>One song: what is wanted of it, what was answered, and the last picture made.</summary>
    private sealed class Entry
    {
        public SetSongStripLook? Wanted { get; set; }
        public bool HasAnswer { get; set; }
        public SongOverview? Overview { get; set; }
        public bool IsDrawing { get; set; }
        public WriteableBitmap? Picture { get; set; }
    }
}
