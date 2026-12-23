using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.DeckTools;

/// <summary>Stops a deck. The bus only has a toggle, so a deck that is already stopped is left alone. The answer waits
/// for the vinyl brake to bring the deck to a stop.</summary>
public sealed class PauseTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck to pause: 1 (left) or 2 (right)." }
          },
          "required": ["deck"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("pause",
        "Pause a playing deck where it is. It may slow down like a record before it stops. Does nothing when the deck is already paused.", Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var state = _snapshot.Deck(deck);
        if (!state.IsPlaying) return new ToolOutcome(_replies.Deck(deck, "already paused"));

        _sender.Send(new TogglePlay(deck, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", deck)));
        return new ToolOutcome(() => !state.IsPlaying, TimeSpan.FromSeconds(_options.PlayWaitSeconds), reached => reached
            ? _replies.Deck(deck, "paused")
            : _replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"deck {deck + 1} did not stop within {_options.PlayWaitSeconds} s")));
    }
}
