using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Sholto.Interface.MainUI.Controls;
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
            screen.Save("transition-editor-blend.png");

            Assert.True(view.FindControl<Control>("BlendTick")!.IsVisible);
            Assert.False(view.FindControl<Control>("CutTick")!.IsVisible);
            Assert.Equal(6, All<RotaryKnob>(view).Count(k => k.Bounds.Width > 0 && k.Palette is not null));
            Assert.Equal(6, All<ToggleButton>(view).Count(t => t.IsEffectivelyEnabled));
            var off = Assert.Single(All<RotaryKnob>(view), k => k.Classes.Contains("off"));
            Assert.Equal("LowKnob", off.Name);
            Assert.Single(All<Viewbox>(view), v => v is { Name: "ComesBack", IsVisible: true });

            All<ToggleButton>(view)[0].IsChecked = false;
            Assert.False(rig.Editor.Out.Vocals);

            view.FindControl<Button>("CutCard")!.Command!.Execute(null);
            screen.Save("transition-editor-cut.png");

            Assert.True(rig.Editor.IsCut);
            Assert.True(view.FindControl<Control>("CutTick")!.IsVisible);
            Assert.DoesNotContain(All<ToggleButton>(view), t => t.IsEffectivelyEnabled);
        }
        finally { screen.Close(); }
    }

    private List<T> All<T>(Control root) where T : Control => root.GetVisualDescendants().OfType<T>().ToList();
}
