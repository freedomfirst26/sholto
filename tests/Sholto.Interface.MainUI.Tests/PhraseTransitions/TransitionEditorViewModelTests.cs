using Avalonia.Input;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The editor's draft: loaded from the App's settings, sent only by Apply.</summary>
public class TransitionEditorViewModelTests
{
    private readonly TransitionEditorRig _rig = new();

    [Fact]
    public void Opens_with_the_current_settings()
    {
        _rig.PublishSettings(_rig.Defaults with { Shape = TransitionShape.Cut, Out = _rig.Open with { Vocals = false, Mid = 0.4 } });

        _rig.Editor.Open();

        Assert.True(_rig.Editor.IsOpen);
        Assert.True(_rig.Editor.IsCut);
        Assert.False(_rig.Editor.Out.Vocals);
        Assert.Equal(0.4, _rig.Editor.Out.Mid);
        Assert.Equal(0, _rig.Editor.In.Low);
        Assert.True(_rig.Editor.In.IsLowOff);
        Assert.True(_rig.Editor.In.LowComesBack);
        Assert.Equal("Deck 1 → Deck 2", _rig.Editor.Title);
    }

    [Fact]
    public void The_title_follows_the_decks()
    {
        _rig.PublishStage(TransitionStage.Armed, fromDeck: 1);

        Assert.Equal("Deck 2 → Deck 1", _rig.Editor.Title);
        Assert.True(_rig.Editor.Out.IsDeck2);
        Assert.False(_rig.Editor.In.IsDeck2);
    }

    [Fact]
    public void Apply_sends_ChangeTransitionSettings()
    {
        _rig.Editor.Open();
        _rig.Editor.Out.Drums = false;
        _rig.Editor.In.Low = 0.5;
        Assert.Empty(_rig.Applied.Received);

        _rig.Editor.Confirm();

        var sent = Assert.Single(_rig.Applied.Received);
        Assert.Equal(new TransitionSettings(TransitionShape.Blend, _rig.Open with { Drums = false }, _rig.Open with { Low = 0.5 }), sent.Settings);
        Assert.False(_rig.Editor.IsOpen);
    }

    [Fact]
    public void Closing_without_apply_sends_nothing_and_forgets_the_draft()
    {
        _rig.Editor.Open();
        _rig.Editor.Out.Drums = false;

        _rig.Editor.Dismiss();
        _rig.Editor.Open();

        Assert.True(_rig.Editor.Out.Drums);
        Assert.Empty(_rig.Applied.Received);
    }

    [Fact]
    public void Reset_loads_the_defaults_without_sending()
    {
        _rig.PublishSettings(_rig.Defaults with { Shape = TransitionShape.Cut });
        _rig.Editor.Open();
        _rig.Editor.In.High = 0;

        _rig.Editor.Back();

        Assert.True(_rig.Editor.IsBlend);
        Assert.Equal(_rig.Defaults.In, _rig.Editor.In.Values);
        Assert.True(_rig.Editor.IsOpen);
        Assert.Empty(_rig.Applied.Received);
    }

    [Fact]
    public void Cut_disables_the_columns()
    {
        _rig.Editor.Open();
        Assert.True(_rig.Editor.Out.IsEnabled);

        _rig.Editor.HandleKey(Key.Right, KeyModifiers.None);

        Assert.True(_rig.Editor.IsCut);
        Assert.False(_rig.Editor.Out.IsEnabled);
        Assert.False(_rig.Editor.In.IsEnabled);
        Assert.True(_rig.Editor.CanConfirm);
    }

    [Fact]
    public void Locked_settings_disable_apply()
    {
        _rig.Editor.Open();

        _rig.PublishSettings(_rig.Defaults, editable: false);

        Assert.False(_rig.Editor.CanConfirm);
        Assert.False(_rig.Editor.CanGoBack);
        Assert.False(_rig.Editor.In.IsEnabled);
        _rig.Editor.SelectCut();
        _rig.Editor.Confirm();
        Assert.True(_rig.Editor.IsBlend);
        Assert.Empty(_rig.Applied.Received);
    }

    [Fact]
    public void Stem_chips_wait_for_stems()
    {
        Assert.False(_rig.Editor.Out.StemsAvailable);

        _rig.PublishStems(0, ready: true);

        Assert.True(_rig.Editor.Out.StemsAvailable);
        Assert.False(_rig.Editor.In.StemsAvailable);
    }

    [Theory]
    [InlineData(TransitionStage.Done)]
    [InlineData(TransitionStage.Cancelled)]
    public void Closes_when_the_transition_is_over(TransitionStage stage)
    {
        _rig.Editor.Open();

        _rig.PublishStage(stage);

        Assert.False(_rig.Editor.IsOpen);
    }
}
