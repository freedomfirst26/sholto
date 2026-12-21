using System.ComponentModel;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <inheritdoc />
public sealed class WizardViewModel : INotifyPropertyChanged
{
    private readonly IReadOnlyList<IWizardStep> _steps;
    private readonly Action _finish;
    private readonly Action _cancel;
    private readonly WizardTab[] _tabs;
    private readonly ModalButtons _middle;
    private readonly ModalButtons _last;
    private int _index;

    public WizardViewModel(IReadOnlyList<IWizardStep> steps, Action finish, Action cancel, string finishLabel)
    {
        if (steps.Count == 0) throw new ArgumentException("A wizard needs at least one step.", nameof(steps));
        _steps = steps;
        _finish = finish;
        _cancel = cancel;
        _tabs = [.. steps.Select((s, i) => new WizardTab(s, i))];
        _middle = new ModalButtons("Cancel", "← Back", "Next →");
        _last = new ModalButtons("Cancel", "← Back", finishLabel);
        foreach (var step in steps) step.PropertyChanged += OnStepChanged;
        SyncTabs();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<IWizardStep> Steps => _steps;

    public IReadOnlyList<WizardTab> Tabs => _tabs;

    public int CurrentIndex => _index;

    public IWizardStep Current => _steps[_index];

    public bool CanGoBack => _index > 0;

    public bool CanGoNext => _index < _steps.Count - 1 && Current.IsValid;

    public bool CanFinish => IsLastStep && Current.IsValid;

    public bool IsLastStep => _index == _steps.Count - 1;

    public string Progress => $"Step {_index + 1} of {_steps.Count}";

    public ModalButtons Buttons => IsLastStep ? _last : _middle;

    public void Restart()
    {
        if (_index != 0) Current.OnLeave();
        _index = 0;
        SyncTabs();
        Current.OnEnter();
        NotifyNavigation();
    }

    public void Next()
    {
        if (CanGoNext) GoTo(_index + 1);
    }

    public void Back()
    {
        if (CanGoBack) GoTo(_index - 1);
    }

    public bool GoTo(int index)
    {
        if (index < 0 || index >= _steps.Count || index == _index) return false;
        for (int i = _index; i < index; i++)
            if (!_steps[i].IsValid) return false;
        Current.OnLeave();
        _index = index;
        SyncTabs();
        Current.OnEnter();
        NotifyNavigation();
        return true;
    }

    public void Finish()
    {
        if (CanFinish) _finish();
    }

    public void Cancel() => _cancel();

    private void SyncTabs()
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            _tabs[i].IsCurrent = i == _index;
            _tabs[i].IsDone = i < _index;
        }
    }

    private void OnStepChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IWizardStep.Summary))
            for (int i = 0; i < _steps.Count; i++)
                if (ReferenceEquals(_steps[i], sender)) _tabs[i].RaiseSummary();
        if (e.PropertyName is nameof(IWizardStep.IsValid) && ReferenceEquals(sender, Current)) NotifyNavigation();
    }

    private void NotifyNavigation()
    {
        foreach (var name in (string[])[nameof(CurrentIndex), nameof(Current), nameof(CanGoBack), nameof(CanGoNext),
                     nameof(CanFinish), nameof(IsLastStep), nameof(Progress), nameof(Buttons)])
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
