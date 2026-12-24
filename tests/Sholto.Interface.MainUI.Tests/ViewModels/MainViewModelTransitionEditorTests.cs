using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Tests.ViewModels;

/// <summary>The pencil on the countdown chip opens the transition editor over the window.</summary>
[Collection(MainViewModelCollection.Name)]
public class MainViewModelTransitionEditorTests
{
    private readonly MainViewModelRig _rig = new();

    private void QueueDeck2()
    {
        var every = new TransitionDeckSettings(true, true, true);
        var settings = new TransitionSettings(TransitionLength.Auto, TransitionStemMove.Switch, every, every);
        _rig.Bus.Publish(new TransitionSettingsChanged(settings, settings, true));
        _rig.Bus.Publish(new TransitionChanged(TransitionStage.Armed, 0, 1, 16, 32, 8, 6, 0, false, TransitionRefusal.None));
    }

    [Fact]
    public void Pencil_opens_the_editor()
    {
        QueueDeck2();
        Assert.False(_rig.Vm.TransitionEditor.IsOpen);

        _rig.Vm.TransitionChip.Edit();

        Assert.True(_rig.Vm.TransitionEditor.IsOpen);
        Assert.Contains(_rig.Vm.TransitionEditor, _rig.Vm.Modals);
        Assert.True(_rig.Vm.IsGuideBlocked);
    }

    [Fact]
    public void Editor_closes_on_apply()
    {
        var sent = _rig.Record<ChangeTransitionSettings>();
        QueueDeck2();
        _rig.Vm.TransitionChip.Edit();
        _rig.Vm.TransitionEditor.SelectSixteen();

        _rig.Vm.TransitionEditor.Confirm();

        Assert.False(_rig.Vm.TransitionEditor.IsOpen);
        Assert.Equal(TransitionLength.Sixteen, Assert.Single(sent.Received).Settings.Length);
    }
}
