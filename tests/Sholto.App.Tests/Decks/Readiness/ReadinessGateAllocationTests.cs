using Sholto.App.Decks;
using Sholto.App.Decks.Readiness;
using Sholto.App.Library;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Messaging;
using Sholto.Data.Appearance;
using Sholto.Data.Decks;
using Sholto.Data.Surface;
using Sholto.TestSupport.Allocation;

namespace Sholto.App.Tests.Decks.Readiness;

/// <summary>Every jog message goes through the gate, about a hundred a second: it must allocate nothing, let through or not.</summary>
public class ReadinessGateAllocationTests
{
    private static readonly Origin From = new(InterfaceIds.Controller, "deck.jog", "jog.top.turn");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_platter_message_allocates_nothing(bool loaded)
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var deck = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create())).Session;
        var other = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()), 1).Session;
        if (loaded) deck.LoadTrack(new Track("/music/a.mp3", "A", "B", TimeSpan.FromMinutes(3)), "/music/a.mp3", []);
        var registry = new ReadinessGatedCommandRegistry(bus, new DeckReadiness(new DeckPair(deck, other), bus), new DeckCommandPolicies());
        var turns = new CountingCommandHandler<TurnPlatter>();
        registry.Register(turns);
        var turn = new TurnPlatter(0, 1, PlatterSurface.Top, false, From);

        void SendMany()
        {
            for (var i = 0; i < 2_000; i++) bus.Send(turn);
        }

        SendMany();
        var result = new AllocationWindows(5).Measure(SendMany);

        Assert.True(result.AllocatingWindows <= 1, result.ToString());
        Assert.Equal(loaded ? 12_000 : 0, turns.Count);
    }
}
