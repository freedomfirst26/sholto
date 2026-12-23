using Microsoft.Extensions.Options;
using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListEditor"/>
/// <remarks>It never judges the revision: whoever loaded <c>current</c> does. A join is kept while both its places are in
/// the set, neighbours or not, so it comes back when the two songs meet again.</remarks>
public sealed class SetListEditor(IJoinCheck joins, IOptions<SetListOptions> options) : ISetListEditor
{
    private readonly IJoinCheck _joins = joins;
    private readonly SetListOptions _options = options.Value;

    public SetEditOutcome Save(StoredSetList? current, SaveSetList command, DateTime now)
    {
        var name = command.Name is null ? current?.Name : command.Name.Trim();
        if (NameProblem(name) is { } nameProblem) return Refuse(nameProblem);
        if (current is null && command.Songs is not { Count: > 0 }) return Refuse("a new set list needs at least one song");
        if (command.Name is null && command.Songs is null) return Refuse("nothing to change: give a name, songs or both");

        var stored = current?.Entries ?? [];
        var entries = stored;
        if (command.Songs is { } drafts)
        {
            if (drafts.Count > _options.MaxSongs)
                return Refuse($"a set list holds at most {_options.MaxSongs} songs; this one has {drafts.Count}");
            if (EntryProblem(stored, drafts) is { } entryProblem) return Refuse(entryProblem);
            entries = Place(stored, drafts);
        }

        var kept = entries.Select(entry => entry.Id).ToHashSet();
        var keptJoins = (current?.Joins ?? []).Where(join => kept.Contains(join.FromEntryId) && kept.Contains(join.ToEntryId)).ToArray();
        return new SetEditOutcome(
            new StoredSetList(current?.Id ?? Guid.NewGuid(), name!, (current?.Revision ?? 0) + 1, current?.CreatedAt ?? now, now, entries, keptJoins),
            "");
    }

    public SetEditOutcome Join(StoredSetList current, SetJoins command, IReadOnlyDictionary<Guid, SongProfile> songs, DateTime now)
    {
        if (command.Joins.Count == 0) return Refuse("give at least one join");

        var planned = current.Joins.ToDictionary(join => (join.FromEntryId, join.ToEntryId));
        var named = new HashSet<Guid>();
        for (var i = 0; i < command.Joins.Count; i++)
        {
            var draft = command.Joins[i];
            if (Apply(draft, current.Entries, songs, planned, named) is { } problem) return Refuse($"join {i + 1}: {problem}");
        }

        return new SetEditOutcome(current with { Revision = current.Revision + 1, UpdatedAt = now, Joins = planned.Values.ToArray() }, "");
    }

    /// <summary>Puts one draft into <paramref name="planned"/>, a working copy that is thrown away when any draft has a problem.</summary>
    private string? Apply(SetJoinDraft draft, IReadOnlyList<StoredSetEntry> entries, IReadOnlyDictionary<Guid, SongProfile> songs,
        Dictionary<(Guid, Guid), StoredSetJoin> planned, HashSet<Guid> named)
    {
        var at = IndexOf(entries, draft.FromEntryId);
        if (at < 0) return $"there is no place {draft.FromEntryId} in this set list";
        if (at == entries.Count - 1) return "the last song has no next song to join";
        if (!named.Add(draft.FromEntryId)) return "the same join is given twice";

        StoredSetEntry from = entries[at], to = entries[at + 1];
        if (draft.Clear)
        {
            planned.Remove((from.Id, to.Id));
            return null;
        }

        SongProfile fromSong = Profile(from, songs), toSong = Profile(to, songs);
        if (_joins.Problem(draft, fromSong, toSong) is { } problem) return problem;
        var note = draft.Note.Trim();
        if (note.Length > _options.MaxNoteLength) return $"a note has at most {_options.MaxNoteLength} characters; this one has {note.Length}";

        planned[(from.Id, to.Id)] = new StoredSetJoin(from.Id, to.Id, draft.FromBar, draft.ToBar, draft.LengthBars, draft.Style,
            SecondsAt(fromSong, draft.FromBar), SecondsAt(toSong, draft.ToBar), fromSong.Bpm, toSong.Bpm, note);
        return null;
    }

    private string? NameProblem(string? name)
    {
        if (string.IsNullOrEmpty(name)) return "a set list needs a name";
        return name.Length > _options.MaxNameLength
            ? $"a set list's name has at most {_options.MaxNameLength} characters; this one has {name.Length}"
            : null;
    }

    private string? EntryProblem(IReadOnlyList<StoredSetEntry> stored, IReadOnlyList<SetSongDraft> drafts)
    {
        var byId = stored.ToDictionary(entry => entry.Id);
        var named = new HashSet<Guid>();
        for (var i = 0; i < drafts.Count; i++)
        {
            var draft = drafts[i];
            if (draft.EntryId == Guid.Empty) continue;
            if (!byId.TryGetValue(draft.EntryId, out var entry)) return $"song {i + 1}: there is no place {draft.EntryId} in this set list";
            if (entry.TrackId != draft.TrackId) return $"song {i + 1}: place {draft.EntryId} holds another song";
            if (!named.Add(draft.EntryId)) return $"song {i + 1}: place {draft.EntryId} is given twice";
        }
        return null;
    }

    /// <summary>The new running order. Places named by id go first, so a draft without an id never takes one named further down.</summary>
    private StoredSetEntry[] Place(IReadOnlyList<StoredSetEntry> stored, IReadOnlyList<SetSongDraft> drafts)
    {
        var byId = stored.ToDictionary(entry => entry.Id);
        var named = drafts.Select(draft => draft.EntryId).ToHashSet();
        var free = stored.Where(entry => !named.Contains(entry.Id)).ToList();
        return drafts.Select(draft => draft.EntryId == Guid.Empty ? ClaimOrMake(free, draft.TrackId) : byId[draft.EntryId]).ToArray();
    }

    private StoredSetEntry ClaimOrMake(List<StoredSetEntry> free, Guid trackId)
    {
        var at = free.FindIndex(entry => entry.TrackId == trackId);
        if (at < 0) return new StoredSetEntry(Guid.NewGuid(), trackId, "", "", "", 0);
        var claimed = free[at];
        free.RemoveAt(at);
        return claimed;
    }

    private int IndexOf(IReadOnlyList<StoredSetEntry> entries, Guid entryId)
    {
        for (var i = 0; i < entries.Count; i++)
            if (entries[i].Id == entryId) return i;
        return -1;
    }

    private SongProfile Profile(StoredSetEntry entry, IReadOnlyDictionary<Guid, SongProfile> songs) =>
        songs.TryGetValue(entry.TrackId, out var song) ? song : new SongProfile(entry.TrackId, SongProfileState.Unknown) { Title = entry.Title };

    private double SecondsAt(SongProfile song, int bar) => song.FirstDownbeatSec + bar * song.BarPeriodSec;

    private SetEditOutcome Refuse(string problem) => new(null, problem);
}
