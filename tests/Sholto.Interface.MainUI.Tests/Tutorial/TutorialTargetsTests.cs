using System.Xml.Linq;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>Keeps the bundled tour honest: every target a step points at is marked with <c>GuideTarget.Id</c> in some
/// main-window view.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TutorialTargetsTests
{
    private const string GuideNamespace = "using:Sholto.Interface.MainUI.Controls.Guide";

    private readonly string _views = new RepoFolder().Combine("src", "Sholto.Interface.MainUI", "Views");

    [Fact]
    public void Every_tour_target_is_set_in_a_view()
    {
        AvaloniaTestApp.EnsureStarted();
        var script = new TutorialScriptLoader(new TutorialScriptFactory()).Load();
        var marked = Directory.EnumerateFiles(_views, "*.axaml")
            .SelectMany(TargetIds)
            .ToHashSet(StringComparer.Ordinal);

        var missing = script.Chapters
            .SelectMany(chapter => chapter.Steps)
            .Where(step => step.TargetId is not null && !marked.Contains(step.TargetId))
            .Select(step => $"{step.Id} → {step.TargetId}")
            .ToList();

        Assert.Empty(missing);
    }

    /// <summary>The deck, search and Track List views carry exactly the ids the tour names for them.</summary>
    [Theory]
    [InlineData("DeckView.axaml", new[]
    {
        "deck", "deck.title", "deck.key", "deck.keylock", "deck.disc", "deck.bpm", "deck.stems", "deck.stemStatus",
        "deck.effects", "deck.waveform", "deck.minimap", "deck.tuner",
    })]
    [InlineData("CuePane.axaml", new[] { "deck.cueTab" })]
    [InlineData("SearchOverlay.axaml", new[] { "search.query", "search.results", "search.slots", "search.rail" })]
    [InlineData("TrackListHeader.axaml", new[] { "library.saveAsCrate", "library.analyseTrackList" })]
    [InlineData("TrackListEmpty.axaml", new[] { "library.list" })]
    public void Each_view_carries_its_guide_targets(string view, string[] expected)
    {
        var ids = TargetIds(Path.Combine(_views, view));

        Assert.Equal(expected.Order(StringComparer.Ordinal), ids.Order(StringComparer.Ordinal));
    }

    private IEnumerable<string> TargetIds(string path) =>
        XDocument.Load(path).Descendants()
            .SelectMany(element => element.Attributes())
            .Where(attribute => attribute.Name.NamespaceName == GuideNamespace && attribute.Name.LocalName == "GuideTarget.Id")
            .Select(attribute => attribute.Value);
}
