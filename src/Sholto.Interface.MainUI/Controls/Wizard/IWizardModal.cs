using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <summary>A modal whose content is a wizard. Its <see cref="IModalContent"/> members follow
/// <see cref="Wizard"/> (title and key hint per step; <c>Buttons</c> are <see cref="WizardViewModel.Buttons"/>;
/// <c>Confirm</c> is Next, or Finish on the last page; <c>Back</c> is <see cref="WizardViewModel.Back"/>; <c>Dismiss</c>
/// is <see cref="WizardViewModel.Cancel"/>) and raise <c>PropertyChanged</c> when the wizard moves.</summary>
public interface IWizardModal : IModalContent
{
    WizardViewModel Wizard { get; }
}
