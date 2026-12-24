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
    public void Defaults_are_auto_with_every_stem_left_alone()
    {
        var every = new TransitionDeckSettings(true, true, true);
        var expected = new TransitionSettings(TransitionLength.Auto, TransitionStemMove.Switch, every, every);

        Assert.Equal(expected, _store.Current);
        Assert.Equal(new TransitionSettingsChanged(expected, expected, true), Assert.Single(_events.Received));
    }

    [Fact]
    public void A_change_is_stored_and_published()
    {
        var wanted = _store.Current with { Length = TransitionLength.Sixteen, Out = _store.Current.Out with { Vocals = false } };

        new ChangeTransitionSettingsCommandHandler(_store).Handle(new ChangeTransitionSettings(wanted, new Origin(InterfaceIds.Bench, "test", "apply")));

        Assert.Equal(wanted, _store.Current);
        Assert.Equal(_store.Current, Last.Current);
        Assert.NotEqual(Last.Defaults, Last.Current);
    }

    [Fact]
    public void A_change_while_locked_is_ignored()
    {
        var before = _store.Current;
        _store.Lock();
        Assert.False(Last.Editable);

        _store.Change(before with { Length = TransitionLength.Four });

        Assert.Equal(before, _store.Current);
        Assert.Equal(before, Last.Current);
    }

    [Fact]
    public void Reset_restores_the_defaults()
    {
        var defaults = _store.Current;
        _store.Change(defaults with { StemMove = TransitionStemMove.Ride });
        _store.Lock();

        _store.Reset();

        Assert.True(_store.Editable);
        Assert.Equal(new TransitionSettingsChanged(defaults, defaults, true), Last);
    }

    [Fact]
    public void A_length_that_is_not_a_choice_becomes_auto()
    {
        _store.Change(_store.Current with { Length = (TransitionLength)7 });

        Assert.Equal(TransitionLength.Auto, _store.Current.Length);
    }

    [Fact]
    public void A_queued_joins_settings_are_where_it_starts_and_what_the_editors_Reset_goes_back_to()
    {
        var defaults = _store.Current;
        var planned = defaults with { Length = TransitionLength.Sixteen, StemMove = TransitionStemMove.Ride };

        _store.Plan(planned);
        Assert.Equal(new TransitionSettingsChanged(planned, planned, true), Last);

        _store.Reset();
        Assert.Equal(new TransitionSettingsChanged(defaults, defaults, true), Last);
    }

    [Fact]
    public void A_queued_join_leaves_what_the_DJ_already_changed_and_a_locked_store_alone()
    {
        var chosen = _store.Current with { Length = TransitionLength.Four };
        _store.Change(chosen);
        _store.Plan(chosen with { Length = TransitionLength.Sixteen });
        Assert.Equal(chosen, _store.Current);

        _store.Reset();
        _store.Lock();
        _store.Plan(chosen);
        Assert.Equal(TransitionLength.Auto, _store.Current.Length);
    }
}
