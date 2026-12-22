using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.DeckTools;

/// <summary>BEAT SYNC: matches a deck's tempo and beat to the other deck.</summary>
public sealed class SyncTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck to change so it matches the other one: 1 (left) or 2 (right)." }
          },
          "required": ["deck"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new("sync",
        "Match a deck's tempo to the other deck and line up its beats. The given deck changes; the other one is left alone. Both need a loaded, analysed track.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        if (_snapshot.Deck(0).Tempo.EffectiveBpm <= 0 || _snapshot.Deck(1).Tempo.EffectiveBpm <= 0)
            return new ToolOutcome(_replies.Error("both decks need a loaded, analysed track to sync"));

        _sender.Send(new SyncDeck(deck, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", deck)));
        return new ToolOutcome(() => _replies.Deck(deck));
    }
}
