using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Sholto.Data.Cues;
using Sholto.Interface.MainUI.Controls.MemoryMarks;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>See <see cref="IMinimapHotCuePainter"/>.</summary>
internal sealed class MinimapHotCuePainter : IMinimapHotCuePainter
{
    private const double HotCueLineWidth = 2;
    private const double HotCueTabWidth = 14;
    private const double HotCueTabHeight = 13;
    private const double HotCueTabRadius = 2;
    private const double HotCueNumberSize = 11;
    private const double HotCueLabelSize = 12;
    private const double HotCueLabelMaxWidth = 96;
    private const double HotCueLabelPad = 3;
    private const double HotCueLabelGap = 2;
    private const int HotCueLabelRows = 3;
    private const double HotCueLabelChipAlpha = 0.85;

    private readonly IMinimapGeometry _geometry;
    private readonly IMinimapCueBrushes _brushes;
    // Hot cue drawing: a dark brush for the outline/halo/on-colour digits and the label chips, plus text cached per cue
    // (rebuilt only when the cues or palette change, never per frame).
    private readonly SolidColorBrush _hotCueDark = new();
    private readonly SolidColorBrush _hotCueChip = new();
    private readonly SolidColorBrush _hotCueLabelText = new();
    private readonly Pen _hotCueOutline;
    private FormattedText[] _padNumbers = [];
    private Geometry?[] _padNumberShapes = [];
    private HotCue[]? _labelCues;
    private HotCue[] _labelOrder = [];
    private FormattedText[] _labelTexts = [];
    private Geometry?[] _labelShapes = [];
    private bool _labelsStale = true;

    public MinimapHotCuePainter(IMinimapGeometry geometry, IMinimapCueBrushes brushes)
    {
        _geometry = geometry;
        _brushes = brushes;
        _hotCueOutline = new Pen(_hotCueDark, 1);
    }

    public void Retone(MinimapPalette palette)
    {
        _hotCueDark.Color = palette.Backdrop.WithOpacity(1);
        _hotCueChip.Color = palette.Backdrop.WithOpacity(HotCueLabelChipAlpha);
        _hotCueLabelText.Color = palette.Label.WithOpacity(1);
        _labelsStale = true;
    }

    public void Draw(DrawingContext context, HotCue[] cues, double trackSecs, double w, double h)
    {
        if (!ReferenceEquals(cues, _labelCues) || _labelsStale) BuildHotCueText(cues);
        Span<double> rowRight = stackalloc double[HotCueLabelRows];
        rowRight.Fill(double.NegativeInfinity);
        double tabTop = h - HotCueTabHeight;
        for (int i = 0; i < _labelOrder.Length; i++)
        {
            var cue = _labelOrder[i];
            double hx = _geometry.XOfSeconds(cue.PositionSec, trackSecs, w);
            var brush = _brushes.For(cue.Colour, dim: false);
            context.FillRectangle(_hotCueDark, new Rect(hx - HotCueLineWidth / 2 - 1, 0, HotCueLineWidth + 2, h));
            context.FillRectangle(brush, new Rect(hx - HotCueLineWidth / 2, 0, HotCueLineWidth, h));

            double tx = Math.Clamp(hx - HotCueTabWidth / 2, 0, Math.Max(0, w - HotCueTabWidth));
            var tab = new Rect(tx + 0.5, tabTop - 0.5, HotCueTabWidth - 1, HotCueTabHeight);
            context.DrawRectangle(brush, _hotCueOutline, tab, HotCueTabRadius, HotCueTabRadius);
            if ((uint)cue.Pad < (uint)_padNumbers.Length)
            {
                var n = _padNumbers[cue.Pad];
                using (context.PushTransform(Matrix.CreateTranslation(tx + (HotCueTabWidth - n.Width) / 2, tabTop + (HotCueTabHeight - n.Height) / 2 - 0.5)))
                    context.DrawGeometry(_hotCueDark, null, _padNumberShapes[cue.Pad]);
            }

            var label = _labelTexts[i];
            double cw = label.Width + 2 * HotCueLabelPad, ch = label.Height + 2;
            double left = tx + HotCueTabWidth + HotCueLabelGap;
            if (left + cw > w) left = Math.Max(0, tx - HotCueLabelGap - cw);
            // Row 0 sits level with the tabs, so it must also clear the next cue's tab; higher rows are above the tabs.
            double nextTab = i + 1 < _labelOrder.Length
                ? Math.Clamp(_geometry.XOfSeconds(_labelOrder[i + 1].PositionSec, trackSecs, w) - HotCueTabWidth / 2, 0, Math.Max(0, w - HotCueTabWidth))
                : double.PositiveInfinity;
            for (int r = 0; r < HotCueLabelRows; r++)
            {
                if (left <= rowRight[r] + HotCueLabelGap) continue;
                if (r == 0 && left < tx && left + cw > nextTab - HotCueLabelGap) continue;
                if (r == 0 && left >= tx && left + cw > nextTab - HotCueLabelGap) continue;
                double top = h - ch - r * (ch + 1) - 1;
                context.DrawRectangle(_hotCueChip, null, new Rect(left, top, cw, ch), 3, 3);
                using (context.PushTransform(Matrix.CreateTranslation(left + HotCueLabelPad, top + 1)))
                    context.DrawGeometry(_hotCueLabelText, null, _labelShapes[i]);
                rowRight[r] = left + cw;
                break;
            }
        }
    }

    private void BuildHotCueText(HotCue[] cues)
    {
        if (_padNumbers.Length == 0)
        {
            _padNumbers = new FormattedText[MemoryMarkMetrics.HotCuePadCount];
            _padNumberShapes = new Geometry?[MemoryMarkMetrics.HotCuePadCount];
            for (int i = 0; i < MemoryMarkMetrics.HotCuePadCount; i++)
                _padNumbers[i] = MakeText((i + 1).ToString(CultureInfo.InvariantCulture), HotCueNumberSize, _hotCueDark, FontWeight.Bold, 0);
            for (int i = 0; i < MemoryMarkMetrics.HotCuePadCount; i++) _padNumberShapes[i] = _padNumbers[i].BuildGeometry(default);
        }
        _labelOrder = [.. cues.OrderBy(c => c.PositionSec)];
        _labelTexts = new FormattedText[_labelOrder.Length];
        _labelShapes = new Geometry?[_labelOrder.Length];
        for (int i = 0; i < _labelOrder.Length; i++)
        {
            var c = _labelOrder[i];
            string text = string.IsNullOrWhiteSpace(c.Name) ? (c.Pad + 1).ToString(CultureInfo.InvariantCulture) : c.Name!;
            _labelTexts[i] = MakeText(text, HotCueLabelSize, _hotCueLabelText, FontWeight.SemiBold, HotCueLabelMaxWidth);
            _labelShapes[i] = _labelTexts[i].BuildGeometry(default);
        }
        _labelCues = cues;
        _labelsStale = false;
    }

    private FormattedText MakeText(string text, double size, IBrush brush, FontWeight weight, double maxWidth)
    {
        var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(Typeface.Default.FontFamily, FontStyle.Normal, weight), size, brush);
        if (maxWidth > 0) { t.MaxTextWidth = maxWidth; t.MaxTextHeight = size * 1.5; t.Trimming = TextTrimming.CharacterEllipsis; }
        return t;
    }
}
