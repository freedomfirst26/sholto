using Avalonia;
using Avalonia.Controls;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>A hot-cue row's number flag. It lays out its children (the empty outline, the cue-colour fill and the
/// numbers) as one shape that grows with <see cref="Growth"/>: at 0 the coloured sliver the closed tab shows, against
/// the card's left border; at 1 the full 20 px flag of the list. The width really changes (no scaling), so the outline
/// keeps its 1 px, and only the arrangement of these few children is redone while it does.</summary>
public sealed class CueFlag : Panel
{
    // -7 puts the sliver flush with the deck's edge once the card's 1.5 px border is rounded to whole pixels at 100 %.
    private const double SliverWidth = 7, SliverOffset = -7, SliverRadius = 2, FullRadius = 4;

    // The part of the growth over which the number fades in: before it the flag is too narrow to hold a digit.
    private const double NumberFrom = 0.45, NumberTo = 0.75;

    public static readonly StyledProperty<double> GrowthProperty =
        AvaloniaProperty.Register<CueFlag, double>(nameof(Growth), 1);

    static CueFlag() => AffectsArrange<CueFlag>(GrowthProperty);

    /// <summary>0 = the closed tab's sliver, 1 = the full flag.</summary>
    public double Growth { get => GetValue(GrowthProperty); set => SetValue(GrowthProperty, value); }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var growth = Math.Clamp(Growth, 0, 1);
        var shape = new Rect(SliverOffset * (1 - growth), 0, SliverWidth + (finalSize.Width - SliverWidth) * growth, finalSize.Height);
        var radius = SliverRadius + (FullRadius - SliverRadius) * growth;
        var number = Math.Clamp((growth - NumberFrom) / (NumberTo - NumberFrom), 0, 1);
        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            switch (child)
            {
                case Border outline: outline.CornerRadius = new CornerRadius(radius); break;
                case CueColourFill fill: fill.CornerRadiusValue = radius; break;
                case TextBlock text: text.Opacity = number; break;
            }
            child.Arrange(shape);
        }
        return finalSize;
    }
}
