using Avalonia.Controls;
using Avalonia.LogicalTree;
using Sholto.Data.Loading;
using Sholto.Data.Stems;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tests.ViewModels;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Views;

/// <summary>The chip under the disc while a track's stems are being made: what it says, and that it fits under the
/// disc (a wider chip would push the title aside).</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class DeckViewStemStatusXamlTests
{
    private readonly DeckViewModelRig _rig = new();

    private void StemsAt(StemsStatus status) =>
        _rig.Bus.Publish(_rig.Content(0, DeckLoadState.Loaded, true, _rig.AnalysisWithBasic() with { Stems = status }, _rig.SomeTrack));

    [Theory]
    [InlineData(0, "Processing stems 0%")]
    [InlineData(100, "Processing stems 100%")]
    public void While_stems_are_made_the_chip_and_its_tooltip_say_processing_stems_and_fit_under_the_disc(int percent, string text)
    {
        var view = new DeckView { DataContext = _rig.Deck };
        var window = new Window { Width = 800, Height = 300, Content = view };
        window.Show();
        try
        {
            StemsAt(new StemsStatus(StemsState.Separating, percent));
            window.UpdateLayout();

            var label = view.GetLogicalDescendants().OfType<TextBlock>().Single(t => t.Text == text);
            var chip = label.GetLogicalAncestors().OfType<Border>().First();
            var disc = (Grid)view.GetLogicalDescendants().OfType<DiscBloomControl>().Single().GetLogicalParent()!;
            Assert.True(chip.IsEffectivelyVisible);
            Assert.Equal(text, ToolTip.GetTip(chip));
            Assert.InRange(chip.Bounds.Width, 1, disc.Bounds.Width);
        }
        finally { window.Close(); }
    }

    [Fact]
    public void Loading_the_made_stems_shows_its_percent_and_does_not_mention_separating()
    {
        StemsAt(new StemsStatus(StemsState.Loading, 40));

        Assert.Equal("Loading stems 40%", _rig.Deck.StemsStatusText);
        Assert.Equal("Loading stems 40%", _rig.Deck.StemsStatusTip);
    }
}
