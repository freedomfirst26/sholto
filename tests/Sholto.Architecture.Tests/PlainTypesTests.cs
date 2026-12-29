using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>Interfaces are for collaborators: something with behaviour that a caller might swap. Data and what the screen
/// shows are used as they are.</summary>
public sealed partial class PlainTypesTests
{
    private readonly ShrinkingBaseline _baseline = new(
        "View models, options and other plain data get no interface.",
        "delete the interface and use the class itself; a test can make a real one.",
        "IDeckSlotViewModel",
        "IToastViewModel",
        "ITourMenuViewModel",
        "ITutorialViewModel");

    private readonly SourceFiles _sources = new();

    [GeneratedRegex(@"^(?:public|internal)\s+interface\s+(?<name>I\w+(?:ViewModel|Options|Record|Dto))\b", RegexOptions.Multiline)]
    private static partial Regex InterfaceForData();

    [Fact]
    public void Plain_types_have_no_interface()
    {
        var problem = _baseline.Problem(_sources.All()
            .SelectMany(path => Found(File.ReadAllText(path)).Select(name => (name, Path.GetRelativePath(_sources.RepoRoot(), path))))
            .ToList());

        Assert.True(problem is null, problem);
    }

    [Theory]
    [InlineData("public interface IDeckViewModel : INotifyPropertyChanged", 1)]
    [InlineData("internal interface ILoopOptions", 1)]
    [InlineData("public interface IDeckViewModelFactory", 0)]
    [InlineData("public sealed class DeckViewModel : IModalContent", 0)]
    public void A_planted_interface_is_found(string code, int hits) => Assert.Equal(hits, Found(code).Count());

    private static IEnumerable<string> Found(string text) => InterfaceForData().Matches(text).Select(match => match.Groups["name"].Value);
}
