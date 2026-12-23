using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.LibraryTools;

/// <summary>Loads a library track into a deck and waits until it is ready to play.</summary>
public sealed class LoadTrackTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies, IOptions<McpOptions> options)
    : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck to load: 1 or 2." },
            "file_path": { "type": "string", "description": "The track's file_path, exactly as search_library gave it." },
            "replace_playing": { "type": "boolean", "description": "true to replace the track even while the deck is playing, which cuts its sound. Default false." }
          },
          "required": ["deck", "file_path"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("load_track",
        "Load a library track into a deck and wait until it is ready to play. Only tracks in Sholto's library can be loaded. "
        + "A playing deck is refused unless replace_playing is true.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var path = arguments.Text("file_path");
        var replacePlaying = arguments.Flag("replace_playing");

        var state = _snapshot.Deck(deck);
        if (state.IsPlaying && !replacePlaying)
            return new ToolOutcome(_replies.Error(
                $"deck {deck + 1} is playing \"{state.Content.Track?.Title}\"; pass replace_playing: true to replace it"));

        // Both are facts, not state: cleared here so what is read below belongs to this load.
        state.LastLoadAccepted = null;
        state.LastLoadFailure = null;
        _sender.Send(new LoadTrackIntoDeck(deck, path, replacePlaying, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", deck)));

        return new ToolOutcome(
            () => HasFailed(state, path) || !IsAccepted(state, path) || HasLanded(state, path),
            TimeSpan.FromSeconds(_options.LoadWaitSeconds),
            _ => Finish(state, path));
    }

    private ToolResult Finish(DeckSnapshot state, string path)
    {
        if (HasFailed(state, path))
            return _replies.Error($"Sholto could not load {path}: it is not in the library or could not be decoded");
        if (!IsAccepted(state, path)) return _replies.Error($"Sholto did not accept the load of {path}");
        if (HasLanded(state, path)) return _replies.Deck(state.Index, "loaded");
        return _replies.Error(string.Create(CultureInfo.InvariantCulture,
            $"the load into deck {state.Index + 1} did not finish within {_options.LoadWaitSeconds} s"));
    }

    private bool HasFailed(DeckSnapshot state, string path) => state.LastLoadFailure?.FilePath == path;

    private bool IsAccepted(DeckSnapshot state, string path) => state.LastLoadAccepted?.FilePath == path;

    private bool HasLanded(DeckSnapshot state, string path) =>
        state.Content.LoadState == DeckLoadState.Loaded && state.FilePath == path;
}
