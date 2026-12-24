using Microsoft.Extensions.Options;
using Sholto.App.Transitions;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

public class TransitionSettingsStoreTests
{
    private readonly RecordingHandler<TransitionSettingsChanged> _events = new();
    private readonly TransitionSettingsStore _store;

    public TransitionSettingsStoreTests()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        bus.Subscribe(_events);
        _store = new TransitionSettingsStore(new TransitionSettingsFactory(Options.Create(new TransitionOptions())), bus);
    }

    private TransitionSettingsChanged Last => _events.Received[^1];

    [Fact]
    public void Defaults_are_blend_with_in_low_off()
    {
        var open = new TransitionDeckSettings(true, true, true, 1, 1, 1);
        var expected = new TransitionSettings(TransitionShape.Blend, open, open with { Low = 0 });

        Assert.Equal(expected, _store.Current);
        Assert.Equal(new TransitionSettingsChanged(expected, expected, true), Assert.Single(_events.Received));
    }

    [Fact]
    public void A_change_is_stored_and_published()
    {
        var wanted = _store.Current with { Out = _store.Current.Out with { Vocals = false, High = 1.5 } };

        new ChangeTransitionSettingsCommandHandler(_store).Handle(new ChangeTransitionSettings(wanted, new Origin(InterfaceIds.Bench, "test", "apply")));

        Assert.False(_store.Current.Out.Vocals);
        Assert.Equal(1, _store.Current.Out.High);   // a level is a cap: never above 1
        Assert.Equal(_store.Current, Last.Current);
        Assert.NotEqual(Last.Defaults, Last.Current);
    }

    [Fact]
    public void A_change_while_locked_is_ignored()
    {
        var before = _store.Current;
        _store.Lock();
        Assert.False(Last.Editable);

        _store.Change(before with { Shape = TransitionShape.Cut });

        Assert.Equal(before, _store.Current);
        Assert.Equal(before, Last.Current);
    }

    [Fact]
    public void Reset_restores_the_defaults()
    {
        var defaults = _store.Current;
        _store.Change(defaults with { Shape = TransitionShape.Cut });
        _store.Lock();

        _store.Reset();

        Assert.True(_store.Editable);
        Assert.Equal(new TransitionSettingsChanged(defaults, defaults, true), Last);
    }

    [Fact]
    public void Cut_keeps_the_column_values()
    {
        var blend = _store.Current with { In = _store.Current.In with { Low = 0.4, Drums = false } };
        _store.Change(blend);

        _store.Change(_store.Current with { Shape = TransitionShape.Cut });
        _store.Change(_store.Current with { Shape = TransitionShape.Blend });

        Assert.Equal(blend, _store.Current);
    }
}
