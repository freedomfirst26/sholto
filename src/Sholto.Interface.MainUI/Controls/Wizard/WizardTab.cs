using System.ComponentModel;

namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <summary>One tab of the bar: a step plus where the wizard is relative to it.</summary>
public sealed class WizardTab(IWizardStep step, int index) : INotifyPropertyChanged
{
    private readonly IWizardStep _step = step;
    private bool _isCurrent;
    private bool _isDone;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Index { get; } = index;

    public string Title => _step.Title;

    public string IconKey => _step.IconKey;

    public string Summary => _step.Summary;

    /// <summary>The page showing (the tab is filled).</summary>
    public bool IsCurrent
    {
        get => _isCurrent;
        internal set => Set(ref _isCurrent, value, nameof(IsCurrent));
    }

    /// <summary>The wizard has moved past this page (the tab shows a tick).</summary>
    public bool IsDone
    {
        get => _isDone;
        internal set => Set(ref _isDone, value, nameof(IsDone));
    }

    internal void RaiseSummary() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Summary)));

    private void Set(ref bool field, bool value, string name)
    {
        if (field == value) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
