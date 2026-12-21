namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <summary>Builds <see cref="WizardViewModel"/>s.</summary>
public interface IWizardFactory
{
    /// <summary>A wizard over <paramref name="steps"/>. <paramref name="finish"/> runs on Finish from the last valid
    /// page, <paramref name="cancel"/> on Cancel; <paramref name="finishLabel"/> labels the last page's primary button.</summary>
    WizardViewModel Create(IReadOnlyList<IWizardStep> steps, Action finish, Action cancel, string finishLabel);
}
