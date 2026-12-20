using System.ComponentModel;
using Sholto.Interface.MainUI.Controls.Wizard;

namespace Sholto.Interface.MainUI.Tests.Wizard;

/// <summary>A wizard step whose validity the test flips.</summary>
public sealed class FakeWizardStep(string id, bool valid = true) : IWizardStep
{
    private bool _valid = valid;

    public event PropertyChangedEventHandler? PropertyChanged;

    public List<string> Log { get; } = [];

    public string Id { get; } = id;

    public string Title => Id;

    public string IconKey => "k";

    public string Summary => "";

    public bool IsValid
    {
        get => _valid;
        set
        {
            _valid = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsValid)));
        }
    }

    public void OnEnter() => Log.Add("enter");

    public void OnLeave() => Log.Add("leave");
}
