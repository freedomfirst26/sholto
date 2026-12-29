using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>One top-level type per file, and the file is named for it, in src, tests and tools. With file-scoped namespaces a top-level declaration is an
/// unindented line, so nested types (indented) do not count.</summary>
public sealed partial class OneTypePerFileTests
{
    private readonly SourceFiles _sources = new();

    [GeneratedRegex(@"^(?:(?:public|internal|file|sealed|abstract|static|partial|readonly|unsafe|ref)\s+)*(?:class|record|struct|interface|enum|delegate)\b")]
    private static partial Regex TopLevelDeclaration();

    [GeneratedRegex(@"^(?:(?:public|internal|file|sealed|abstract|static|partial|readonly|unsafe|ref)\s+)*(?:record\s+(?:struct|class)|class|record|struct|interface|enum|delegate\s+[\w<>?\[\],.]+)\s+(?<name>[A-Za-z_]\w*)")]
    private static partial Regex TypeName();

    [Theory]
    [InlineData("src")]
    [InlineData("tests")]
    [InlineData("tools")]
    public void EverySourceFileHoldsAtMostOneTopLevelType(string area)
    {
        var offending = _sources.Under(area)
            .Select(path => (Path: path, Count: File.ReadLines(path).Count(line => TopLevelDeclaration().IsMatch(line))))
            .Where(file => file.Count > 1)
            .Select(file => $"{Path.GetRelativePath(_sources.RepoRoot(), file.Path)}: {file.Count} top-level types")
            .ToList();

        Assert.True(offending.Count == 0,
            "One top-level type per file. Fix: move each extra type to a file of its own, named for it:" + Environment.NewLine
            + string.Join(Environment.NewLine, offending));
    }

    [Theory]
    [InlineData("src")]
    [InlineData("tests")]
    [InlineData("tools")]
    public void EverySourceFileIsNamedForItsType(string area)
    {
        var offending = _sources.Under(area)
            .Select(path => (Path: path, Type: DeclaredType(File.ReadLines(path))))
            .Where(file => file.Type is not null && !IsNamedFor(file.Path, file.Type))
            .Select(file => $"{Path.GetRelativePath(_sources.RepoRoot(), file.Path)}: holds {file.Type}")
            .ToList();

        Assert.True(offending.Count == 0,
            "A file is named for the type in it. Fix: rename the file (or the type) so they match:" + Environment.NewLine
            + string.Join(Environment.NewLine, offending));
    }

    [Theory]
    [InlineData("Deck.cs", "public sealed class Deck(int number)", true)]
    [InlineData("StateChannel.cs", "internal sealed class StateChannel<T> where T : struct", true)]
    [InlineData("Deck.Looping.cs", "public sealed partial class Deck", true)]
    [InlineData("Deck.cs", "public sealed class Decks", false)]
    [InlineData("DeckHelpers.cs", "public readonly record struct Deck(int Number);", false)]
    public void A_planted_wrong_file_name_is_found(string file, string declaration, bool matches) =>
        Assert.Equal(matches, IsNamedFor(file, DeclaredType([declaration])!));

    private static string? DeclaredType(IEnumerable<string> lines) =>
        lines.Select(line => TypeName().Match(line)).FirstOrDefault(match => match.Success)?.Groups["name"].Value;

    // "Deck.Looping.cs" is a part of the partial class Deck.
    private static bool IsNamedFor(string path, string type) => Path.GetFileName(path).Split('.')[0] == type;

    [Theory]
    [InlineData("src")]
    [InlineData("tests")]
    [InlineData("tools")]
    public void ScanFindsSourceFiles(string area)
    {
        // Guards the scan: an empty list would make the rule pass without checking anything.
        Assert.NotEmpty(_sources.Under(area));
    }
}
