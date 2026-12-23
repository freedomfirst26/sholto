using Avalonia.Media;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>The still picture, pixel by pixel.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class SetSongStripPainterTests
{
    private readonly OverviewRig _rig = new();
    private readonly SongProfile _song = new WorkedExampleSong().Create();

    [Fact]
    public void The_section_line_is_three_high_in_the_sections_colours_over_an_empty_row()
    {
        using var picture = Pixels(overview: null);

        Assert.Equal(_rig.Theme.Minimap.Intro.ToSk(), picture.GetPixel(10, 0));
        Assert.Equal(_rig.Theme.Minimap.Drop.ToSk(), picture.GetPixel(100, 2));
        Assert.Equal(_rig.Theme.Minimap.Outro.ToSk(), picture.GetPixel(620, 0));
        Assert.Equal(0, picture.GetPixel(100, 3).Alpha);
        Assert.Equal(0, picture.GetPixel(64, 0).Alpha);     // the gap before the drop on bar 16
    }

    [Fact]
    public void The_waveform_fills_the_rest_in_the_decks_style()
    {
        float[] Full(float level) => [.. Enumerable.Repeat(level, 2048)];
        using var picture = Pixels(new SongOverview(Full(1), Full(0), Full(0)));

        Assert.Equal(_rig.Theme.Waveform.ThreeBandLow.ToSk(), picture.GetPixel(300, 18));
        Assert.Equal(0, picture.GetPixel(300, 3).Alpha);
    }

    private SKBitmap Pixels(SongOverview? overview)
    {
        using var image = _rig.Paint(_rig.Look(_song), overview);
        return SKBitmap.FromImage(image!);
    }
}
