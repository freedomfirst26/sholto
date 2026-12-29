using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>A join's round picture on the rail. <see cref="Icon"/> picks the drawing and the theme colour, through the
/// control's own styles; open, it is larger and filled.</summary>
public partial class JoinNode : UserControl
{
    public static readonly StyledProperty<SetJoinIcon> IconProperty = AvaloniaProperty.Register<JoinNode, SetJoinIcon>(nameof(Icon));
    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<JoinNode, bool>(nameof(IsOpen));
    public static readonly StyledProperty<bool> IsBareProperty = AvaloniaProperty.Register<JoinNode, bool>(nameof(IsBare));
    public static readonly StyledProperty<Geometry?> GlyphProperty = AvaloniaProperty.Register<JoinNode, Geometry?>(nameof(Glyph));

    public JoinNode() => InitializeComponent();

    public SetJoinIcon Icon { get => GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }

    /// <summary>Only the drawing, without its ring: inside the countdown pill.</summary>
    public bool IsBare { get => GetValue(IsBareProperty); set => SetValue(IsBareProperty, value); }

    /// <summary>The drawing, set by the style for <see cref="Icon"/>.</summary>
    public Geometry? Glyph { get => GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
}
