using Avalonia.Controls;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The transition editor's body; binds to a <see cref="PhraseTransitions.TransitionEditorViewModel"/>.
/// <see cref="Controls.Modal.ModalShell"/> supplies the scrim, panel, title, buttons and keys.</summary>
public partial class TransitionEditorOverlay : UserControl
{
    public TransitionEditorOverlay() => InitializeComponent();
}
