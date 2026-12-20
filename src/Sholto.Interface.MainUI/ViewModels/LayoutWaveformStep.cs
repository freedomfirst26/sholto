using System.ComponentModel;
using Sholto.Interface.MainUI.Controls.Wizard;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The Layout Wizard's second and last page: pick the waveform style. Always valid.</summary>
public sealed class LayoutWaveformStep : IWizardStep
{
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add { }
        remove { }
    }

    public string Id => "waveform";

    public string Title => "Waveform";

    public string IconKey => "WizardWaveformGlyph";

    public bool IsValid => true;

    public string Summary => "";

    public void OnEnter() { }

    public void OnLeave() { }
}
