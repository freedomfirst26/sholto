using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.SetLists;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Entities;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.App.Storage.SetLists;

/// <summary>SQLite-backed store for set lists. Short-lived context per call; every read is one statement, so it never sees
/// half of a save.</summary>
internal sealed class SqliteSetListStore(IDbContextFactory<SholtoDbContext> factory) : ISetListStore
{
    /// <summary>SQLITE_CONSTRAINT_UNIQUE. The name is the only unique index on these tables; a repeated key has its own code.</summary>
    private const int UniqueIndexViolation = 2067;

    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    /// <summary>Every set, newest edit first. Only joins between songs that are neighbours now count as planned.</summary>
    public async Task<IReadOnlyList<SetListSummary>> ListAsync()
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.SetLists
            .AsNoTracking()
            .OrderByDescending(s => s.UpdatedAt)
            .Select(s => new
            {
                s.Id, s.Name, s.Revision, s.UpdatedAt,
                Songs = s.Entries.Count,
                JoinsPlanned = db.SetListJoins.Count(j => j.FromEntry.SetListId == s.Id && j.ToEntry.Position == j.FromEntry.Position + 1),
            })
            .ToListAsync();
        return rows.Select(r => new SetListSummary(r.Id, r.Name, r.Revision, r.Songs, r.JoinsPlanned, Utc(r.UpdatedAt))).ToList();
    }

    public async Task<StoredSetList?> FindAsync(Guid id)
    {
        await using var db = _factory.CreateDbContext();
        var row = await db.SetLists
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Name, s.Revision, s.CreatedAt, s.UpdatedAt,
                Entries = s.Entries
                    .OrderBy(e => e.Position)
                    .Select(e => new
                    {
                        Entry = new StoredSetEntry(e.Id, e.TrackId, e.Track.Path, e.Track.Title, e.Track.Artist, e.Track.DurationSecs),
                        Joins = e.JoinsOut
                            .OrderBy(j => j.ToEntry.Position)
                            .Select(j => new StoredSetJoin(j.FromEntryId, j.ToEntryId, j.FromBar, j.ToBar,
                                new TransitionSettings(j.Length, j.StemMove, new TransitionDeckSettings(j.OutDrums, j.OutVocals, j.OutInstrumental),
                                    new TransitionDeckSettings(j.InDrums, j.InVocals, j.InInstrumental)),
                                j.FromSec, j.ToSec, j.FromBpm, j.ToBpm, j.Note))
                            .ToList(),
                    })
                    .ToList(),
            })
            .FirstOrDefaultAsync();
        return row is null ? null : new StoredSetList(id, row.Name, row.Revision, Utc(row.CreatedAt), Utc(row.UpdatedAt),
            row.Entries.Select(e => e.Entry).ToList(), row.Entries.SelectMany(e => e.Joins).ToList());
    }

    public async Task<SetListSaveOutcome> SaveAsync(StoredSetList set, int expectedRevision)
    {
        await using var db = _factory.CreateDbContext();
        // Takes the write lock at once, so nothing changes between the checks and the writes.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var row = await db.SetLists.Include(s => s.Entries).ThenInclude(e => e.JoinsOut).FirstOrDefaultAsync(s => s.Id == set.Id);
        if (row is null && expectedRevision != 0) return SetListSaveOutcome.NotFound;
        if (row is not null && row.Revision != expectedRevision) return SetListSaveOutcome.Stale;
        if (await db.SetLists.AnyAsync(s => s.Name == set.Name && s.Id != set.Id)) return SetListSaveOutcome.NameTaken;
        var trackIds = set.Entries.Select(e => e.TrackId).Distinct().ToList();
        if (await db.Tracks.CountAsync(t => trackIds.Contains(t.Id)) != trackIds.Count) return SetListSaveOutcome.UnknownSong;

        if (row is null)
        {
            row = new SetList { Id = set.Id, CreatedAt = set.CreatedAt };
            db.SetLists.Add(row);
        }
        row.Name = set.Name;
        row.Revision = expectedRevision + 1;
        row.UpdatedAt = set.UpdatedAt;

        try
        {
            await SaveSongsAsync(db, row, set);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueIndexViolation })
        {
            return SetListSaveOutcome.NameTaken;
        }
        await transaction.CommitAsync();
        return SetListSaveOutcome.Saved;
    }

    public async Task<SetListSaveOutcome> DeleteAsync(Guid id, int expectedRevision)
    {
        await using var db = _factory.CreateDbContext();
        int deleted = await db.SetLists.Where(s => s.Id == id && s.Revision == expectedRevision).ExecuteDeleteAsync();
        if (deleted > 0) return SetListSaveOutcome.Saved;
        return await db.SetLists.AnyAsync(s => s.Id == id) ? SetListSaveOutcome.Stale : SetListSaveOutcome.NotFound;
    }

    /// <summary>Makes the set's places and joins those of <paramref name="set"/>. What goes is deleted first, so the foreign
    /// keys hold at every statement. A join to a place that is no longer in the set goes with that place.</summary>
    private async Task SaveSongsAsync(SholtoDbContext db, SetList row, StoredSetList set)
    {
        var entries = row.Entries.ToDictionary(e => e.Id);
        var joins = row.Entries.SelectMany(e => e.JoinsOut).ToDictionary(j => (j.FromEntryId, j.ToEntryId));
        var wantedEntries = set.Entries.Select(e => e.Id).ToHashSet();
        var wantedJoins = set.Joins
            .Where(j => wantedEntries.Contains(j.FromEntryId) && wantedEntries.Contains(j.ToEntryId))
            .ToDictionary(j => (j.FromEntryId, j.ToEntryId));

        db.SetListJoins.RemoveRange(joins.Where(j => !wantedJoins.ContainsKey(j.Key)).Select(j => j.Value));
        db.SetListEntries.RemoveRange(entries.Values.Where(e => !wantedEntries.Contains(e.Id)));
        await db.SaveChangesAsync();

        for (int position = 0; position < set.Entries.Count; position++)
        {
            var wanted = set.Entries[position];
            if (!entries.TryGetValue(wanted.Id, out var entry))
            {
                entry = new SetListEntry { Id = wanted.Id, SetListId = row.Id };
                db.SetListEntries.Add(entry);
            }
            entry.TrackId = wanted.TrackId;
            entry.Position = position;
        }
        foreach (var (pair, wanted) in wantedJoins)
        {
            if (!joins.TryGetValue(pair, out var join))
            {
                join = new SetListJoin { FromEntryId = wanted.FromEntryId, ToEntryId = wanted.ToEntryId };
                db.SetListJoins.Add(join);
            }
            Fill(join, wanted);
        }
        await db.SaveChangesAsync();
    }

    private void Fill(SetListJoin join, StoredSetJoin wanted)
    {
        join.FromBar = wanted.FromBar;
        join.ToBar = wanted.ToBar;
        join.Length = wanted.Settings.Length;
        join.StemMove = wanted.Settings.StemMove;
        join.OutDrums = wanted.Settings.Out.Drums;
        join.OutVocals = wanted.Settings.Out.Vocals;
        join.OutInstrumental = wanted.Settings.Out.Instrumental;
        join.InDrums = wanted.Settings.In.Drums;
        join.InVocals = wanted.Settings.In.Vocals;
        join.InInstrumental = wanted.Settings.In.Instrumental;
        join.FromSec = wanted.FromSec;
        join.ToSec = wanted.ToSec;
        join.FromBpm = wanted.FromBpm;
        join.ToBpm = wanted.ToBpm;
        join.Note = wanted.Note;
    }

    /// <summary>SQLite keeps no time zone, so a time comes back unmarked.</summary>
    private DateTime Utc(DateTime stored) => DateTime.SpecifyKind(stored, DateTimeKind.Utc);
}
