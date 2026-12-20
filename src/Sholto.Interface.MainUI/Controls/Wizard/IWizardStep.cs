using System.ComponentModel;

namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <summary>One page of a wizard. The wizard shows it as a tab (icon + title) and moves to it only when the
/// pages before it allow. Raise <c>PropertyChanged</c> for <see cref="IsValid"/> and <see cref="Summary"/>
/// when they change while the wizard is open.</summary>
public interface IWizardStep : INotifyPropertyChanged
{
    /// <summary>Stable name, unique within the wizard.</summary>
    string Id { get; }

    /// <summary>The tab's label.</summary>
    string Title { get; }

    /// <summary>Resource key of the tab's icon geometry (a <c>StreamGeometry</c> in the application resources).</summary>
    string IconKey { get; }

    /// <summary>The page has what it needs, so the wizard may move past it.</summary>
    bool IsValid { get; }

    /// <summary>Short text for the tab's tooltip once the wizard has moved on (what was picked), or empty.</summary>
    string Summary { get; }

    /// <summary>The wizard arrived at this page.</summary>
    void OnEnter();

    /// <summary>The wizard is leaving this page.</summary>
    void OnLeave();
}
