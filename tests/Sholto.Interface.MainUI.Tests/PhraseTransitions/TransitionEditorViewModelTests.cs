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
        _rig.PublishSettings(new TransitionSettings(TransitionLength.Eight, TransitionStemMove.Ride, _rig.Every with { Vocals = false }, _rig.Every));

        _rig.Editor.Open();

        Assert.True(_rig.Editor.IsOpen);
        Assert.True(_rig.Editor.IsEight);
        Assert.True(_rig.Editor.IsRide);
        Assert.False(_rig.Editor.Out.Vocals);
        Assert.True(_rig.Editor.In.Vocals);
        Assert.Equal("Deck 1 → Deck 2", _rig.Editor.Title);
    }

    [Fact]
    public void Auto_shows_the_length_it_gives()
    {
        _rig.Editor.Open();

        Assert.True(_rig.Editor.IsAuto);
        Assert.Equal("16 bars", _rig.Editor.AutoBars);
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
        _rig.Editor.SelectThirtyTwo();
        _rig.Editor.Out.Drums = false;
        _rig.Editor.In.Instrumental = false;
        Assert.Empty(_rig.Applied.Received);

        _rig.Editor.Confirm();

        var sent = Assert.Single(_rig.Applied.Received);
        Assert.Equal(new TransitionSettings(TransitionLength.ThirtyTwo, TransitionStemMove.Switch,
            _rig.Every with { Drums = false }, _rig.Every with { Instrumental = false }), sent.Settings);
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
        _rig.PublishSettings(_rig.Defaults with { Length = TransitionLength.Four });
        _rig.Editor.Open();
        _rig.Editor.In.Vocals = false;

        _rig.Editor.Back();

        Assert.True(_rig.Editor.IsAuto);
        Assert.Equal(_rig.Defaults.In, _rig.Editor.In.Values);
        Assert.True(_rig.Editor.IsOpen);
        Assert.Empty(_rig.Applied.Received);
    }

    [Fact]
    public void Arrow_keys_walk_the_lengths_and_the_stem_move()
    {
        _rig.Editor.Open();

        _rig.Editor.HandleKey(Key.Left, KeyModifiers.None);
        Assert.True(_rig.Editor.IsAuto);
        var seen = new List<bool>();
        for (int i = 0; i < 5; i++)
        {
            _rig.Editor.HandleKey(Key.Right, KeyModifiers.None);
            seen.Add(i switch
            {
                0 => _rig.Editor.IsFour,
                1 => _rig.Editor.IsEight,
                2 => _rig.Editor.IsSixteen,
                _ => _rig.Editor.IsThirtyTwo,
            });
        }
        Assert.All(seen, Assert.True);

        _rig.Editor.HandleKey(Key.Down, KeyModifiers.None);
        Assert.True(_rig.Editor.IsRide);
        _rig.Editor.HandleKey(Key.Up, KeyModifiers.None);
        Assert.True(_rig.Editor.IsSwitch);
    }

    [Fact]
    public void The_hints_say_what_an_unlit_stem_does()
    {
        _rig.Editor.Open();
        Assert.Equal("Unlit stems go off at IN", _rig.Editor.Out.Hint);
        Assert.Equal("Unlit stems come on at OUT", _rig.Editor.In.Hint);

        _rig.Editor.SelectRide();

        Assert.Equal("Unlit stems fade out by OUT", _rig.Editor.Out.Hint);
        Assert.Equal("Unlit stems fade in by OUT", _rig.Editor.In.Hint);
    }

    [Fact]
    public void Locked_settings_disable_apply()
    {
        _rig.Editor.Open();

        _rig.PublishSettings(_rig.Defaults, editable: false);

        Assert.False(_rig.Editor.CanConfirm);
        Assert.False(_rig.Editor.CanGoBack);
        Assert.False(_rig.Editor.In.IsEnabled);
        _rig.Editor.SelectFour();
        _rig.Editor.Confirm();
        Assert.True(_rig.Editor.IsAuto);
        Assert.Empty(_rig.Applied.Received);
    }

    [Fact]
    public void Missing_stems_are_named_and_what_still_works()
    {
        Assert.StartsWith("Stems are not ready on either deck", _rig.Editor.StemsNote);

        _rig.PublishStems(0, ready: true);
        Assert.StartsWith("Deck 2's stems are not ready", _rig.Editor.StemsNote);
        Assert.Contains("start, the markers and the countdown still work", _rig.Editor.StemsNote);

        _rig.PublishStems(1, ready: true);
        Assert.Equal(string.Empty, _rig.Editor.StemsNote);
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
