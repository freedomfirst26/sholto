using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Tests.Modal;

internal static class ModalShellExtensions
{
    /// <summary>A left press on the dimmed area around the modal.</summary>
    public static void PressScrim(this ModalShell shell)
    {
        var scrim = shell.FindControl<Grid>("Scrim")!;
        var pointer = new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true);
        scrim.RaiseEvent(new PointerPressedEventArgs(scrim, pointer, new Border(), default, 0,
            new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed),
            KeyModifiers.None) { RoutedEvent = InputElement.PointerPressedEvent });
    }

    /// <summary>A click on one of the shell's own buttons, by name.</summary>
    public static void Click(this ModalShell shell, string button) =>
        shell.FindControl<Button>(button)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}
