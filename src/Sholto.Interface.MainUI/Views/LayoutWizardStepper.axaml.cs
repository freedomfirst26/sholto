using Avalonia.Controls;
using Avalonia.Interactivity;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The Layout Wizard's page tabs (Theme | Waveform), shown in the modal shell's header. Clicking the
/// other tab jumps to that page: back always, forward as Next does (the theme page is always valid).</summary>
public partial class LayoutWizardStepper : UserControl
{
    public LayoutWizardStepper() => InitializeComponent();

    private void OnThemeClick(object? sender, RoutedEventArgs e) => (DataContext as ILayoutWizardViewModel)?.Back();

    private void OnWaveformClick(object? sender, RoutedEventArgs e) => (DataContext as ILayoutWizardViewModel)?.Next();
}
