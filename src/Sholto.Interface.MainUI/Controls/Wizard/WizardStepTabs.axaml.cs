using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <summary>The wizard's tab bar: one segmented tab per step of the <see cref="WizardViewModel"/> in its DataContext,
/// the current one filled, finished ones ticked. Clicking a tab is <see cref="WizardViewModel.GoTo"/>.</summary>
public partial class WizardStepTabs : UserControl
{
    /// <summary>Width of one tab; the bar is this times the number of steps.</summary>
    private const double TabWidth = 130;

    public WizardStepTabs()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Bar.Width = (DataContext as WizardViewModel)?.Tabs.Count * TabWidth ?? double.NaN;
    }

    private void OnTabClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: WizardTab tab }) (DataContext as WizardViewModel)?.GoTo(tab.Index);
    }
}
