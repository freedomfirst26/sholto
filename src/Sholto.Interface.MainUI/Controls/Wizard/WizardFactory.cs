namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <inheritdoc />
public sealed class WizardFactory : IWizardFactory
{
    public IWizard Create(IReadOnlyList<IWizardStep> steps, Action finish, Action cancel, string finishLabel) =>
        new WizardViewModel(steps, finish, cancel, finishLabel);
}
