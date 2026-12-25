using Sholto.App.Audio.Native;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>A lent array must not get back to the pool while the engine may read it.</summary>
public sealed class BufferLifetimeTests
{
    private readonly NativeHarness _harness = new();

    [Fact]
    public void Unload_keeps_the_array_until_the_release_event()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Deck.Unload();
        _harness.Apply();
        _harness.Frame();
        Assert.Empty(_harness.Pool.Returned);

        _harness.Api.ReleaseAll();
        _harness.Frame();
        Assert.Single(_harness.Pool.Returned);
    }

    [Fact]
    public void A_second_load_before_the_first_is_applied_keeps_both()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Frame();
        Assert.Empty(_harness.Pool.Returned);
        Assert.Equal(2, _harness.Loans.Outstanding);

        // The engine lets go of the first only.
        _harness.Api.Events.Enqueue(new sh_event { kind = NativeMethods.SH_EV_BUFFER_RELEASED, a = _harness.Api.Lent[0].id });
        _harness.Frame();
        Assert.Single(_harness.Pool.Returned);
        Assert.Equal(1, _harness.Loans.Outstanding);
    }

    [Theory]
    [InlineData(NativeMethods.SH_ERR_QUEUE_FULL)]
    [InlineData(NativeMethods.SH_ERR_STATE)]
    public void A_failed_load_holds_no_loan_and_the_deck_keeps_its_reference(int status)
    {
        _harness.Api.Fail["load"] = status;

        _harness.Deck.LoadTrack(_harness.Track());

        Assert.False(_harness.Deck.IsLoaded);
        Assert.Equal(0, _harness.Loans.Outstanding);
        // The caller goes on to retain the buffer for analysis.
        Assert.Empty(_harness.Pool.Returned);
        _harness.Deck.Unload();
        Assert.Single(_harness.Pool.Returned);
    }

    [Fact]
    public void A_failed_stem_switch_holds_none_of_the_four()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Api.Fail["switch"] = NativeMethods.SH_ERR_STATE;
        var stems = _harness.Stems();

        _harness.Deck.SwitchToStems(_harness.Deck.PrepareStems(stems), stems);

        Assert.False(_harness.Deck.HasStems);
        Assert.Equal(1, _harness.Loans.Outstanding);
        Assert.Empty(_harness.Pool.Returned);
    }

    [Fact]
    public void Stems_come_back_one_release_at_a_time()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        var stems = _harness.Stems();
        _harness.Deck.SwitchToStems(_harness.Deck.PrepareStems(stems), stems);
        _harness.Deck.Dispose();
        _harness.Frame();
        Assert.Empty(_harness.Pool.Returned);

        _harness.Api.ReleaseAll();
        _harness.Frame();

        Assert.Equal(5, _harness.Pool.Returned.Count);
        Assert.Equal(0, _harness.Loans.Outstanding);
    }

    [Fact]
    public void Destroying_the_engine_gives_back_only_after_the_call_returned()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Deck.Unload();
        var returnedDuringDestroy = -1;
        _harness.Api.WhileDestroying = () => returnedDuringDestroy = _harness.Pool.Returned.Count;

        _harness.Session.Destroy();

        Assert.Equal(0, returnedDuringDestroy);
        Assert.Single(_harness.Pool.Returned);
    }

    [Fact]
    public void A_destroy_that_fails_keeps_every_pin()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Deck.Unload();
        _harness.Api.Fail["destroy"] = NativeMethods.SH_ERR_PANIC;

        _harness.Session.Destroy();

        Assert.Empty(_harness.Pool.Returned);
        Assert.Equal(1, _harness.Loans.Outstanding);
    }

    [Fact]
    public void A_fault_keeps_the_loans_until_the_engine_is_destroyed()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Api.Fail["unload"] = NativeMethods.SH_ERR_FAULTED;
        _harness.Api.Events.Enqueue(new sh_event { kind = NativeMethods.SH_EV_FAULT });

        _harness.Deck.Unload();
        _harness.Frame();

        Assert.Empty(_harness.Pool.Returned);
        _harness.Session.Destroy();
        Assert.Single(_harness.Pool.Returned);
    }

    [Fact]
    public void A_new_engine_is_lent_what_is_on_the_deck_again()
    {
        _harness.Deck.LoadTrack(_harness.Track());

        _harness.Session.Restart();

        Assert.True(_harness.Deck.IsLoaded);
        Assert.Equal(1, _harness.Loans.Outstanding);
        Assert.Empty(_harness.Pool.Returned);
        Assert.Equal(2, _harness.Api.Lent.Count);
    }

    [Fact]
    public void A_load_with_no_engine_releases_the_callers_reference_and_throws()
    {
        _harness.Session.Destroy();

        Assert.Throws<InvalidOperationException>(() => _harness.Deck.LoadTrack(_harness.Track()));
        Assert.Single(_harness.Pool.Returned);
    }
}
