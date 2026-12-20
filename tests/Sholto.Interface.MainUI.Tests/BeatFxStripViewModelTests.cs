using Sholto.Data;
using Sholto.Data.BeatFx;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The Beat FX strip: everything shown comes from the App's <see cref="BeatFxChanged"/>; every click sends the
/// Beat FX command it stands for, stamped as a MainUI <c>ui.beatfx.*</c> control.</summary>
public class BeatFxStripViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly RecordingCommandSender _sender;
    private readonly BeatFxStripViewModel _vm;

    public BeatFxStripViewModelTests()
    {
        _bus.Register(new F9RecordingCommandHandler<ToggleBeatFx>());
        _bus.Register(new F9RecordingCommandHandler<StepBeatFxSelect>());
        _bus.Register(new F9RecordingCommandHandler<StepBeatFxBeats>());
        _bus.Register(new F9RecordingCommandHandler<SetBeatFxLevel>());
        _bus.Register(new F9RecordingCommandHandler<SetBeatFxChannel>());
        _sender = new RecordingCommandSender(_bus);
        _vm = new BeatFxStripViewModel(_sender, _bus);
    }

    [Fact]
    public void Before_any_event_it_shows_the_start_up_state()
    {
        Assert.False(_vm.IsOn);
        Assert.Equal("Echo", _vm.EffectName);
        Assert.Equal("EffectEchoGlyph", _vm.EffectGlyph);
        Assert.Equal("1/2", _vm.BeatsLabel);
        Assert.Equal(0.5, _vm.Level);
        Assert.True(_vm.IsBoth);
        Assert.False(_vm.IsDeck1);
        Assert.False(_vm.IsDeck2);
    }

    [Fact]
    public void An_event_fills_every_property_and_notifies_it()
    {
        var changed = new List<string?>();
        _vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _bus.Publish(new BeatFxChanged("reverb", "Reverb", 1, 4, 4, 0.7, true, BeatFxChannel.Both));

        Assert.True(_vm.IsOn);
        Assert.Equal("Reverb", _vm.EffectName);
        Assert.Equal("EffectReverbGlyph", _vm.EffectGlyph);
        Assert.Equal("4", _vm.BeatsLabel);
        Assert.Equal(0.7, _vm.Level);
        Assert.True(_vm.IsBoth);
        string[] all =
        [
            nameof(IBeatFxStripViewModel.IsOn), nameof(IBeatFxStripViewModel.EffectName), nameof(IBeatFxStripViewModel.EffectGlyph),
            nameof(IBeatFxStripViewModel.BeatsLabel), nameof(IBeatFxStripViewModel.Level), nameof(IBeatFxStripViewModel.IsDeck1),
            nameof(IBeatFxStripViewModel.IsDeck2), nameof(IBeatFxStripViewModel.IsBoth),
        ];
        Assert.All(all, name => Assert.Contains(name, changed));
    }

    [Theory]
    [InlineData("flanger", "EffectFlangerGlyph", BeatFxChannel.Deck1)]
    [InlineData("filter", "EffectFilterGlyph", BeatFxChannel.Deck2)]
    public void Each_effect_has_its_glyph_and_each_channel_its_chip(string id, string glyph, BeatFxChannel channel)
    {
        _bus.Publish(new BeatFxChanged(id, id, 2, 4, 16, 0.5, false, channel));

        Assert.Equal(glyph, _vm.EffectGlyph);
        Assert.Equal(channel == BeatFxChannel.Deck1, _vm.IsDeck1);
        Assert.Equal(channel == BeatFxChannel.Deck2, _vm.IsDeck2);
        Assert.False(_vm.IsBoth);
    }

    public static TheoryData<string, ICommand> Clicks()
    {
        Origin O(string control, string gesture = "click") => new(InterfaceIds.MainUI, control, gesture);
        return new()
        {
            { "toggle", new ToggleBeatFx(O("ui.beatfx.toggle")) },
            { "prev", new StepBeatFxSelect(-1, O("ui.beatfx.select.prev")) },
            { "next", new StepBeatFxSelect(+1, O("ui.beatfx.select.next")) },
            { "shorter", new StepBeatFxBeats(-1, O("ui.beatfx.shorter")) },
            { "longer", new StepBeatFxBeats(+1, O("ui.beatfx.longer")) },
            { "deck1", new SetBeatFxChannel(BeatFxChannel.Deck1, O("ui.beatfx.channel")) },
            { "deck2", new SetBeatFxChannel(BeatFxChannel.Deck2, O("ui.beatfx.channel")) },
            { "both", new SetBeatFxChannel(BeatFxChannel.Both, O("ui.beatfx.channel")) },
            { "level", new SetBeatFxLevel(0.8, O("ui.beatfx.level", "drag")) },
        };
    }

    [Theory]
    [MemberData(nameof(Clicks))]
    public void Each_control_sends_its_command(string control, ICommand expected)
    {
        Action act = control switch
        {
            "toggle" => _vm.Toggle,
            "prev" => _vm.SelectPrevious,
            "next" => _vm.SelectNext,
            "shorter" => _vm.Shorter,
            "longer" => _vm.Longer,
            "deck1" => _vm.ChooseDeck1,
            "deck2" => _vm.ChooseDeck2,
            "both" => _vm.ChooseBoth,
            _ => () => _vm.Level = 0.8,
        };

        act();

        Assert.Equal(expected, Assert.Single(_sender.Sent));
    }

    [Fact]
    public void Setting_the_level_does_not_move_it_until_the_App_answers()
    {
        _vm.Level = 0.9;

        Assert.Equal(0.5, _vm.Level);
    }
}
