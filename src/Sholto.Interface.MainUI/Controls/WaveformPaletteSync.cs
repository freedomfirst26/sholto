using Avalonia.Media;
using Sholto.Data.Decks;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

internal sealed class WaveformPaletteSync : IWaveformPaletteSync
{
    // A neutral section is a quiet tint of the label colour, as on the minimap.
    private const byte NeutralAlpha = 0x55;

    private WaveformPalette? _baked;
    private WaveformPalette? _penFor;
    private IPen? _pen;
    private WaveformPalette? _cueColoursFor;
    private SKColor[] _cueColours = [];
    private MinimapPalette? _kindColoursFor;
    private SKColor[] _kindColours = [];

    public void MarkBaked(WaveformPalette palette) => _baked = palette;

    public bool NeedsRebake(WaveformPalette next, IWaveformStyleStrategy? style) =>
        _baked is null || style is null || !style.BakesSameColours(_baked, next);

    public SKColor ToSk(Color c) => new(c.R, c.G, c.B, c.A);

    public SKColor LoopColour(WaveformPalette p, bool gridNudged) =>
        gridNudged ? ToSk(p.GridEdit).WithAlpha(0xA0) : ToSk(p.Loop);   // red once the grid was nudged

    public WaveformLiveColours LiveColours(WaveformPalette p) =>
        new(ToSk(p.Playhead), ToSk(p.BeatTick), ToSk(p.Marker),
            ToSk(p.Vocal).WithAlpha(0xD0), ToSk(p.VocalInactive).WithAlpha(0xB0), ToSk(p.SnapGlow).WithAlpha(0xF0), ToSk(p.Edge).WithAlpha(0x99), ToSk(p.CuePoint), ToSk(p.GridFitMark), ToSk(p.VocalClash));

    public IPen GridEditPen(WaveformPalette p)
    {
        if (_pen is null || !ReferenceEquals(_penFor, p))
        {
            _pen = new Pen(new SolidColorBrush(Color.FromArgb(0xE0, p.GridEdit.R, p.GridEdit.G, p.GridEdit.B)), 2);
            _penFor = p;
        }
        return _pen;
    }

    public SKColor[] CueColours(WaveformPalette palette)
    {
        if (ReferenceEquals(palette, _cueColoursFor)) return _cueColours;
        var colours = new SKColor[palette.Cues.Count];
        for (var i = 0; i < colours.Length; i++) colours[i] = ToSk(palette.Cues[i]);
        _cueColours = colours;
        _cueColoursFor = palette;
        return colours;
    }

    public SKColor[] SectionKindColours(MinimapPalette palette)
    {
        if (ReferenceEquals(_kindColoursFor, palette)) return _kindColours;
        var kinds = Enum.GetValues<DeckSectionKind>();
        var colours = new SKColor[(int)kinds.Max() + 1];   // indexed by value, and the values have a gap
        foreach (var kind in kinds)
        {
            var c = ToSk(palette.For(kind));
            colours[(int)kind] = kind == DeckSectionKind.Section ? c.WithAlpha(NeutralAlpha) : c;
        }
        _kindColoursFor = palette;
        _kindColours = colours;
        return colours;
    }
}
