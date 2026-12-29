using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Sholto.Interface.MainUI.Views;

/// <summary>Shown instead of the app when the sound engine cannot be used. Its one button quits.</summary>
public partial class SoundEngineMissingWindow : Window
{
    public SoundEngineMissingWindow(ResourceDictionary theme)
    {
        Resources.MergedDictionaries.Add(theme);
        InitializeComponent();
    }

    private void OnQuitClick(object? sender, RoutedEventArgs e) => Close();
}
