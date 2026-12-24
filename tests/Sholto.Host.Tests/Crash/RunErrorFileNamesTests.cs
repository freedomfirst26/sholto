using Sholto.Host.Crash;

namespace Sholto.Host.Tests.Crash;

/// <summary>A run's file name says which process, when it started and whether it closed normally, and reads back.</summary>
public sealed class RunErrorFileNamesTests
{
    private readonly RunErrorFileNames _names = new();
    private readonly RunErrorFile _run = new(new DateTime(2026, 12, 24, 10, 15, 0, 123, DateTimeKind.Utc), 4321, ClosedNormally: false);

    [Fact]
    public void A_name_reads_back_as_the_same_run()
    {
        var name = _names.NameOf(_run);

        Assert.Equal("errors-20261224T101500123Z-4321.log", name);
        Assert.True(_names.TryRead("/logs/" + name, out var read));
        Assert.Equal(_run, read);
    }

    [Fact]
    public void A_closed_run_reads_back_as_closed()
    {
        var closed = _run with { ClosedNormally = true };

        Assert.True(_names.TryRead(_names.NameOf(closed), out var read));
        Assert.Equal(closed, read);
    }

    [Theory]
    [InlineData("errors-.log")]
    [InlineData("errors-20261224T101500123Z.log")]
    [InlineData("errors-yesterday-4321.log")]
    [InlineData("errors-20261224T101500123Z-x.log")]
    [InlineData("crash-2026-12-24.log")]
    [InlineData(".new-errors-20261224T101500123Z-4321.log")]
    public void Any_other_file_is_not_a_run(string name) => Assert.False(_names.TryRead(name, out _));
}
