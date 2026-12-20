using Avalonia;
using Avalonia.Controls;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Controls.Wizard;

/// <summary>Hosts any wizard modal: <see cref="ModalShell"/>'s panel, title and buttons, the
/// <see cref="WizardStepTabs"/> bar top right, and the current step's content as <see cref="Body"/>.</summary>
public partial class WizardShell : UserControl
{
    public static readonly StyledProperty<IWizardModal?> ModalProperty =
        AvaloniaProperty.Register<WizardShell, IWizardModal?>(nameof(Modal));

    public static readonly StyledProperty<object?> BodyProperty =
        AvaloniaProperty.Register<WizardShell, object?>(nameof(Body));

    public WizardShell() => InitializeComponent();

    public IWizardModal? Modal
    {
        get => GetValue(ModalProperty);
        set => SetValue(ModalProperty, value);
    }

    /// <summary>The step content; it sees the modal as its DataContext.</summary>
    public object? Body
    {
        get => GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ModalProperty)
        {
            Shell.Modal = Modal;
            Tabs.DataContext = Modal?.Wizard;
        }
        else if (change.Property == BodyProperty) Shell.Body = Body;
    }
}
