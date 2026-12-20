using System.ComponentModel;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <summary>A multi-page flow: ordered steps, one current. Back is always allowed; forward (Next, or jumping
/// ahead with <see cref="GoTo"/>) only while every page before the target is valid.</summary>
public interface IWizard : INotifyPropertyChanged
{
    /// <summary>The steps, in order.</summary>
    IReadOnlyList<IWizardStep> Steps { get; }

    /// <summary>One entry per step, for the tab bar.</summary>
    IReadOnlyList<WizardTab> Tabs { get; }

    int CurrentIndex { get; }

    IWizardStep Current { get; }

    bool CanGoBack { get; }

    /// <summary>There is a next page and the current one is valid.</summary>
    bool CanGoNext { get; }

    /// <summary>On the last page and it is valid.</summary>
    bool CanFinish { get; }

    bool IsLastStep { get; }

    /// <summary>"Step 1 of 2".</summary>
    string Progress { get; }

    /// <summary>Cancel, ← Back, and Next → (or the finish label on the last page), for a modal's button bar.</summary>
    ModalButtons Buttons { get; }

    /// <summary>Back to the first page, entering it. Call when the wizard opens.</summary>
    void Restart();

    void Next();

    void Back();

    /// <summary>Move to <paramref name="index"/>: backwards always, forwards only when the page you leave and every
    /// one between is valid. Returns whether it moved.</summary>
    bool GoTo(int index);

    /// <summary>Run the finish action. Ignored unless <see cref="CanFinish"/>.</summary>
    void Finish();

    void Cancel();
}
