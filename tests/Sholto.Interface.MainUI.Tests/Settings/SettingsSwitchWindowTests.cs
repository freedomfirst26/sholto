using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Sholto.Data.Assistant;
using Sholto.Interface.MainUI.Tests.HeadlessWindows;
using Sholto.Interface.MainUI.Tests.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Settings;

/// <summary>The AI assistant switch in the real main window, with real keys and clicks.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public sealed class SettingsSwitchWindowTests : IDisposable
{
    private readonly TourWindowRig _rig = new();
    private readonly F9RecordingCommandHandler<SetAssistantAccess> _sent = new();

    public SettingsSwitchWindowTests()
    {
        _rig.Bus.Register(_sent);
        _rig.Bus.Publish(new AssistantAccessChanged(true, null));
        _rig.Vm.OpenSettings();
        _rig.Settle();
    }

    public void Dispose() => _rig.Close();

    private ToggleSwitch Switch => _rig.Window.GetVisualDescendants().OfType<ToggleSwitch>().Single(s => s.Name == "AssistantSwitch");

    [Theory]
    [InlineData(Key.Space)]
    [InlineData(Key.Enter)]
    public void A_key_on_the_switch_flips_it_once_and_reaches_nothing_else(Key key)
    {
        _rig.Press(Key.Tab);
        _rig.Press(Key.Tab);

        _rig.Window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        _rig.Window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        _rig.Settle();

        Assert.False(Assert.Single(_sent.Received).On);
        Assert.False(Switch.IsChecked);
        Assert.True(_rig.Vm.Settings.IsOpen);
        Assert.False(_rig.Vm.IsSearchOpen); // what Space does anywhere else
    }

    [Fact]
    public void A_click_flips_it_and_space_afterwards_is_not_a_second_flip()
    {
        _rig.Click(Switch);
        Assert.False(Assert.Single(_sent.Received).On);

        _rig.Window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
        _rig.Window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
        _rig.Settle();

        Assert.Single(_sent.Received);
        Assert.False(_rig.Vm.IsSearchOpen);
    }

    [Fact]
    public void The_apps_state_moves_the_switch_without_a_command()
    {
        _rig.Bus.Publish(new AssistantAccessChanged(false, null));
        _rig.Settle();

        Assert.False(Switch.IsChecked);
        Assert.Empty(_sent.Received);
    }

    [Fact]
    public void The_problem_line_shows_only_while_there_is_one()
    {
        Assert.False(ProblemText().IsEffectivelyVisible);

        _rig.Bus.Publish(new AssistantAccessChanged(true, "Another Sholto has it."));
        _rig.Settle();

        Assert.True(ProblemText().IsEffectivelyVisible);
        Assert.Equal("Another Sholto has it.", ProblemText().Text);
        var icon = Assert.Single(((Grid)ProblemText().Parent!).Children.OfType<Avalonia.Controls.Shapes.Path>());
        Assert.NotNull(icon.Data);
    }

    private TextBlock ProblemText() =>
        _rig.Window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "AssistantProblem");
}
