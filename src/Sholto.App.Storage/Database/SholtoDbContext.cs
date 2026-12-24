using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Tags;
using Sholto.App.Storage.Entities;

namespace Sholto.App.Storage.Database;

/// <summary>
/// Single DbContext for the Sholto library database. Owned indirectly through
/// IDbContextFactory&lt;SholtoDbContext&gt; — contexts are short-lived per
/// operation, not shared across threads.
/// </summary>
internal sealed class SholtoDbContext : DbContext
{
    public DbSet<Track> Tracks => Set<Track>();
    public DbSet<BasicAnalysisRecord> BasicAnalyses => Set<BasicAnalysisRecord>();
    public DbSet<KeyAnalysisRecord> KeyAnalyses => Set<KeyAnalysisRecord>();
    public DbSet<BpmOverride> BpmOverrides => Set<BpmOverride>();
    public DbSet<GridAdjustment> GridAdjustments => Set<GridAdjustment>();
    public DbSet<ImportedGrid> ImportedGrids => Set<ImportedGrid>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<TrackTag> TrackTags => Set<TrackTag>();
    public DbSet<Crate> Crates => Set<Crate>();
    public DbSet<CrateTrack> CrateTracks => Set<CrateTrack>();
    public DbSet<VocalRegionEdit> VocalRegionEdits => Set<VocalRegionEdit>();
    public DbSet<Marker> Markers => Set<Marker>();
    public DbSet<MarkerLink> MarkerLinks => Set<MarkerLink>();
    public DbSet<SetList> SetLists => Set<SetList>();
    public DbSet<SetListEntry> SetListEntries => Set<SetListEntry>();
    public DbSet<SetListJoin> SetListJoins => Set<SetListJoin>();
    public DbSet<VocalDetection> VocalDetections => Set<VocalDetection>();

    public SholtoDbContext(DbContextOptions<SholtoDbContext> options) : base(options) { }

    protected override void ConfigureConventions(ModelConfigurationBuilder cb)
    {
        // All Guid keys/FKs are stored as lowercase text; force EF to encode them
        // the same way so equality and FK inserts match. See LowercaseGuidConverter.
        cb.Properties<Guid>().HaveConversion<LowercaseGuidConverter>();
    }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Track>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.Path).IsUnique();
            e.Property(t => t.Path).IsRequired();
            e.Property(t => t.Title).IsRequired();
            e.Property(t => t.Artist).IsRequired();
            e.Property(t => t.Genre).IsRequired().HasDefaultValue("");
            e.Property(t => t.Rating).HasDefaultValue(0);
        });

        mb.Entity<BasicAnalysisRecord>(e =>
        {
            e.HasKey(x => x.TrackId);
            e.HasOne(x => x.Track)
                .WithOne(t => t.BasicAnalysis)
                .HasForeignKey<BasicAnalysisRecord>(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<KeyAnalysisRecord>(e =>
        {
            e.HasKey(x => x.TrackId);
            e.HasOne(x => x.Track)
                .WithOne(t => t.KeyAnalysis)
                .HasForeignKey<KeyAnalysisRecord>(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<BpmOverride>(e =>
        {
            e.HasKey(x => x.TrackId);
            e.HasOne(x => x.Track)
                .WithOne(t => t.BpmOverride)
                .HasForeignKey<BpmOverride>(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<GridAdjustment>(e =>
        {
            e.HasKey(x => x.TrackId);
            e.HasOne(x => x.Track)
                .WithOne(t => t.GridAdjustment)
                .HasForeignKey<GridAdjustment>(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<ImportedGrid>(e =>
        {
            e.HasKey(x => x.TrackId);
            e.HasOne(x => x.Track)
                .WithOne(t => t.ImportedGrid)
                .HasForeignKey<ImportedGrid>(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<VocalRegionEdit>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Track)
                .WithMany(t => t.VocalRegionEdits)
                .HasForeignKey(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.TrackId);
        });

        mb.Entity<Setting>(e => e.HasKey(s => s.Key));

        mb.Entity<Tag>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Name).IsRequired().HasMaxLength(Sholto.App.Library.Tags.TagNameNormalizer.MaxLength);
            e.HasIndex(t => t.Name).IsUnique().HasDatabaseName("IX_Tags_Name");
            e.Property(t => t.Name).UseCollation("NOCASE");
        });

        mb.Entity<TrackTag>(e =>
        {
            e.HasKey(x => new { x.TrackId, x.TagId });
            e.HasOne(x => x.Track)
                .WithMany(t => t.TrackTags)
                .HasForeignKey(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tag)
                .WithMany(t => t.TrackTags)
                .HasForeignKey(x => x.TagId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.TagId);
        });

        mb.Entity<Crate>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.HasIndex(c => c.Name).IsUnique().HasDatabaseName("IX_Crates_Name");
            e.Property(c => c.Name).UseCollation("NOCASE");
        });

        mb.Entity<CrateTrack>(e =>
        {
            e.HasKey(x => new { x.CrateId, x.TrackId });
            e.HasOne(x => x.Crate)
                .WithMany(c => c.CrateTracks)
                .HasForeignKey(x => x.CrateId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Track)
                .WithMany(t => t.CrateTracks)
                .HasForeignKey(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.TrackId);
        });

        mb.Entity<Marker>(e =>
        {
            e.HasKey(m => m.Id);
            e.HasOne(m => m.Track)
                .WithMany(t => t.Markers)
                .HasForeignKey(m => m.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(m => m.Kind).HasConversion<string>();
            e.HasIndex(m => m.TrackId);
            e.HasIndex(m => new { m.TrackId, m.Slot });
        });

        mb.Entity<MarkerLink>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Transition).HasConversion<string>();
            // Deleting either endpoint marker removes the link. Restrict rather than
            // cascade so a marker delete can't fan out unexpectedly — the app clears
            // links explicitly. (SQLite needs the FKs spelled out to build the table.)
            e.HasOne(l => l.FromMarker)
                .WithMany()
                .HasForeignKey(l => l.FromMarkerId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(l => l.ToMarker)
                .WithMany()
                .HasForeignKey(l => l.ToMarkerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(l => l.FromMarkerId);
            e.HasIndex(l => l.ToMarkerId);
        });

        mb.Entity<SetList>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).ValueGeneratedNever();
            e.Property(s => s.Name).IsRequired().HasMaxLength(100).UseCollation("NOCASE");
            e.HasIndex(s => s.Name).IsUnique().HasDatabaseName("IX_SetLists_Name");
        });

        mb.Entity<SetListEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasOne(x => x.SetList)
                .WithMany(s => s.Entries)
                .HasForeignKey(x => x.SetListId)
                .OnDelete(DeleteBehavior.Cascade);
            // Restrict: a song must never vanish silently from a set.
            e.HasOne(x => x.Track)
                .WithMany()
                .HasForeignKey(x => x.TrackId)
                .OnDelete(DeleteBehavior.Restrict);
            // Not unique: a reorder rewrites positions row by row, and a unique index would trip halfway.
            e.HasIndex(x => new { x.SetListId, x.Position });
            e.HasIndex(x => x.TrackId);
        });

        mb.Entity<SetListJoin>(e =>
        {
            e.HasKey(j => new { j.FromEntryId, j.ToEntryId });
            e.HasOne(j => j.FromEntry)
                .WithMany(x => x.JoinsOut)
                .HasForeignKey(j => j.FromEntryId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(j => j.ToEntry)
                .WithMany()
                .HasForeignKey(j => j.ToEntryId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(j => j.Length).HasConversion<string>();
            e.Property(j => j.StemMove).HasConversion<string>();
            e.Property(j => j.Note).IsRequired().HasMaxLength(200).HasDefaultValue("");
            e.HasIndex(j => j.ToEntryId);
        });

        mb.Entity<VocalDetection>(e =>
        {
            e.HasKey(x => x.TrackId);
            e.Property(x => x.Regions).IsRequired();
            e.HasOne(x => x.Track)
                .WithOne()
                .HasForeignKey<VocalDetection>(x => x.TrackId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
