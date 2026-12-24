using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Tests.Tutorial;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The editor in a real ModalShell, headless.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TransitionEditorXamlTests
{
    [Fact]
    public void View_renders()
    {
        AvaloniaTestApp.EnsureStarted();
        var rig = new TransitionEditorRig();
        rig.PublishStems(0, ready: true);
        rig.PublishStems(1, ready: true);
        var view = new TransitionEditorOverlay();
        var screen = new TourTestWindow(700, 460, new ModalShell { Modal = rig.Editor, Body = view });
        try
        {
            rig.Editor.Open();
            screen.Save("transition-editor.png");

            Assert.Equal(["LengthAuto", "StemSwitch"], Chosen(view));
            Assert.Equal(6, All<ToggleButton>(view).Count(t => t.IsEffectivelyEnabled));
            Assert.False(view.FindControl<Control>("StemsNote")!.IsVisible);

            All<ToggleButton>(view)[0].IsChecked = false;
            Assert.False(rig.Editor.Out.Vocals);

            view.FindControl<Button>("Length16")!.Command!.Execute(null);
            view.FindControl<Button>("StemRide")!.Command!.Execute(null);
            rig.PublishStems(1, ready: false);
            screen.Save("transition-editor-16.png");

            Assert.Equal(["Length16", "StemRide"], Chosen(view));
            Assert.True(view.FindControl<Control>("StemsNote")!.IsVisible);
            Assert.Equal(3, All<ToggleButton>(view).Count(t => t.IsEffectivelyEnabled));
        }
        finally { screen.Close(); }
    }

    private IEnumerable<string?> Chosen(Control view) => All<Button>(view).Where(b => b.Classes.Contains("chosen")).Select(b => b.Name);

    private List<T> All<T>(Control root) where T : Control => root.GetVisualDescendants().OfType<T>().ToList();
}
