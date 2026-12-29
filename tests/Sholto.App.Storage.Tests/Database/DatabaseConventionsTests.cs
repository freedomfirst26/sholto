using Microsoft.EntityFrameworkCore;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Entities;

namespace Sholto.App.Storage.Tests.Database;

/// <summary>Two settings that broke the library when they were wrong: ids in another case are not found again ("analysis lost
/// between restarts"), and without WAL and a busy timeout the analysis writers lock each other out.</summary>
public sealed class DatabaseConventionsTests : IDisposable
{
    private readonly TempSqliteDatabase _file = new();
    private readonly SholtoDbContext _db;

    public DatabaseConventionsTests()
    {
        ISholtoDbContextOptionsFactory options = new SholtoDbContextOptionsFactory();
        _db = new SholtoDbContext(options.Create(_file.Path));
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _file.Dispose();
    }

    [Fact]
    public void An_id_is_stored_as_lowercase_text()
    {
        var id = new Guid("ABCDEF01-2345-6789-ABCD-EF0123456789");
        _db.Tracks.Add(new Track { Id = id, Path = "/music/a.flac", Title = "A", Artist = "B" });
        _db.SaveChanges();

        Assert.Equal("abcdef01-2345-6789-abcd-ef0123456789", Read("SELECT Id FROM Tracks"));
    }

    [Fact]
    public void Every_id_column_goes_through_the_lowercase_converter()
    {
        var ids = _db.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties())
            .Where(property => property.ClrType == typeof(Guid) || property.ClrType == typeof(Guid?)).ToList();
        Assert.NotEmpty(ids);

        var others = ids.Where(property => property.GetTypeMapping().Converter is not LowercaseGuidConverter)
            .Select(property => $"{property.DeclaringType.DisplayName()}.{property.Name}").ToList();

        Assert.True(others.Count == 0,
            "Ids are stored as lowercase text, or lookups miss them. Fix: leave the conversion to SholtoDbContext.ConfigureConventions. Not converted: "
            + string.Join(", ", others));
    }

    [Fact]
    public void Writers_wait_for_each_other_instead_of_failing()
    {
        _db.Database.OpenConnection();

        Assert.Equal("wal", Read("PRAGMA journal_mode;"));
        Assert.True(Convert.ToInt64(Read("PRAGMA busy_timeout;")) >= 1000, "Keep a busy_timeout in SqlitePragmaInterceptor: without it a second writer fails at once.");
    }

    private object? Read(string sql)
    {
        _db.Database.OpenConnection();
        using var command = _db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
