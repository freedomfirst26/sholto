using System.ComponentModel;
using Sholto.Interface.MainUI.Controls.Wizard;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The Layout Wizard's first page: pick a theme. Always valid (a theme is always selected). Its summary
/// is the picked theme's name, the tab's tooltip once the wizard has moved on.</summary>
public sealed class LayoutThemeStep : IWizardStep
{
    private string _summary = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id => "theme";

    public string Title => "Theme";

    public string IconKey => "WizardThemeGlyph";

    public bool IsValid => true;

    public string Summary
    {
        get => _summary;
        set
        {
            if (_summary == value) return;
            _summary = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Summary)));
        }
    }

    public void OnEnter() { }

    public void OnLeave() { }
}
