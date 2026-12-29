using Microsoft.Extensions.Options;
using Sholto.Host.Crash;

namespace Sholto.Host.Tests.Crash;

/// <summary>The fatal error is found by how its line starts, with a few lines before it and a bounded number after.</summary>
public sealed class FatalErrorFinderTests
{
    private readonly FatalErrorFinder _finder = new(Options.Create(new ErrorCaptureOptions { LinesBefore = 2, LinesAfter = 3 }));

    [Fact]
    public void It_keeps_the_error_and_the_lines_around_it()
    {
        var found = _finder.Find(["one", "two", "three", "Fatal error.", "System.AccessViolationException: x", "   at A"]);

        Assert.Equal("Fatal error.", found?.Headline);
        Assert.Equal(["two", "three", "Fatal error.", "System.AccessViolationException: x", "   at A"], found?.Lines);
    }

    [Fact]
    public void A_long_stack_is_cut()
    {
        var found = _finder.Find([.. Enumerable.Repeat("Stack overflow.", 1), .. Enumerable.Range(0, 50).Select(i => $"   at F{i}")]);

        Assert.Equal(["Stack overflow.", "   at F0", "   at F1", "(cut here)"], found?.Lines);
    }

    [Theory]
    [InlineData("Unhandled exception. System.InvalidOperationException: boom")]
    [InlineData("Process terminated.")]
    [InlineData("double free or corruption (out)")]
    [InlineData("free(): invalid pointer")]
    [InlineData("terminate called after throwing an instance of 'std::bad_alloc'")]
    public void Each_way_of_giving_up_is_known(string line) => Assert.Equal(line, _finder.Find(["", line])?.Headline);

    [Fact]
    public void Ordinary_chatter_is_not_an_error() =>
        Assert.Null(_finder.Find(["Gtk-Message: Failed to load module", "a Fatal error. in the middle", ""]));
}
