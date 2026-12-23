using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.DeckTools;

/// <summary>Starts a deck. The bus only has a toggle, so a deck that already plays is left alone. The last stretch of a
/// track (<see cref="PlayPhase.Ending"/>) counts as playing: a toggle there would stop the deck.</summary>
public sealed class PlayTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck to start: 1 (left) or 2 (right)." }
          },
          "required": ["deck"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("play",
        "Start a loaded deck playing from where its playhead is. Does nothing when the deck is already playing.", Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var state = _snapshot.Deck(deck);
        if (!state.IsLoaded) return new ToolOutcome(_replies.Error($"deck {deck + 1} has no track loaded"));
        if (state.IsPlaying) return new ToolOutcome(_replies.Deck(deck, "already playing"));

        _sender.Send(new TogglePlay(deck, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", deck)));
        return new ToolOutcome(() => state.IsPlaying, TimeSpan.FromSeconds(_options.PlayWaitSeconds), reached => reached
            ? _replies.Deck(deck, "playing")
            : _replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"deck {deck + 1} did not start playing within {_options.PlayWaitSeconds} s")));
    }
}
