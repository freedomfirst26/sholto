using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Sholto.Data.Loading;
using Sholto.Data.Stems;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Views;
using Sholto.Interface.MainUI.Tests.ViewModels;

namespace Sholto.Interface.MainUI.Tests.Views;

/// <summary>The deck's three bands (the disc bloom's bass / mid / high glows) as XAML: a stem turned down
/// greys the band SHIFT + its EQ knob rides, in the theme's muted colour, and the band returns to its own
/// colour as soon as the stem comes back up.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class DeckViewStemBandXamlTests
{
    private readonly DeckViewModelRig _rig = new();
    private readonly SholtoTheme _theme = new ThemeStackFactory(new RecordingLogFactory()).Build().Context.Current;

    private (DeckView View, DiscBloomControl Bloom, Grid Disc) Build()
    {
        var view = new DeckView { DataContext = _rig.Deck };
        view.Resources["SholtoTextMuted"] = _theme.TextMuted;
        view.Resources["SholtoWaveformPalette"] = _theme.Waveform;
        var bloom = view.GetLogicalDescendants().OfType<DiscBloomControl>().Single();
        var disc = (Grid)bloom.GetLogicalParent()!;
        return (view, bloom, disc);
    }

    private void StemsReady() =>
        _rig.Bus.Publish(_rig.Content(0, DeckLoadState.Loaded, true, _rig.AnalysisWithBasic() with { HasStems = true }, _rig.SomeTrack));

    private Color Band(Color c) => Color.FromArgb(0xFF, c.R, c.G, c.B);

    private Color Muted => Band(((ISolidColorBrush)_theme.TextMuted).Color);

    [Fact]
    public void With_every_stem_up_the_bands_keep_their_colours_and_the_disc_has_no_tooltip()
    {
        var (_, bloom, disc) = Build();
        StemsReady();

        Assert.Equal(Band(_theme.Waveform.Low), bloom.GlowColour(0));
        Assert.Equal(Band(_theme.Waveform.Mid), bloom.GlowColour(1));
        Assert.Equal(Band(_theme.Waveform.High), bloom.GlowColour(2));
        Assert.Null(ToolTip.GetTip(disc));
    }

    [Theory]
    [InlineData(0, 0, "Bass band: drums stem down")]
    [InlineData(2, 1, "Mid band: instrumental stem down")]
    [InlineData(1, 2, "High band: vocals stem down")]
    public void A_muted_stem_greys_its_band_and_unmuting_restores_it(int stem, int band, string tip)
    {
        var (_, bloom, disc) = Build();
        StemsReady();
        var normal = bloom.GlowColour(band);

        _rig.Bus.Publish(new StemMuteChanged(0, stem, true));

        Assert.Equal(Muted, bloom.GlowColour(band));
        Assert.Equal(tip, ToolTip.GetTip(disc));

        _rig.Bus.Publish(new StemMuteChanged(0, stem, false));

        Assert.Equal(normal, bloom.GlowColour(band));
        Assert.Null(ToolTip.GetTip(disc));
    }

    [Fact]
    public void A_stem_turned_to_silence_greys_its_band_and_turning_it_up_restores_it()
    {
        var (_, bloom, _) = Build();
        StemsReady();

        _rig.Bus.Publish(new StemLevelChanged(0, 0, 0.0));
        Assert.Equal(Muted, bloom.GlowColour(0));
        Assert.Equal(Band(_theme.Waveform.Mid), bloom.GlowColour(1));
        Assert.Equal(Band(_theme.Waveform.High), bloom.GlowColour(2));

        _rig.Bus.Publish(new StemLevelChanged(0, 0, 0.8));
        Assert.Equal(Band(_theme.Waveform.Low), bloom.GlowColour(0));
    }

    [Fact]
    public void The_other_decks_stems_leave_this_deck_alone()
    {
        var (_, bloom, _) = Build();
        StemsReady();

        _rig.Bus.Publish(new StemMuteChanged(1, 0, true));

        Assert.Equal(Band(_theme.Waveform.Low), bloom.GlowColour(0));
    }

    [Fact]
    public void Before_the_stems_are_in_no_band_is_greyed_and_it_greys_once_they_land()
    {
        var (_, bloom, disc) = Build();
        _rig.Bus.Publish(new StemMuteChanged(0, 1, true));

        Assert.Equal(Band(_theme.Waveform.High), bloom.GlowColour(2));
        Assert.Null(ToolTip.GetTip(disc));

        StemsReady();

        Assert.Equal(Muted, bloom.GlowColour(2));
    }
}
