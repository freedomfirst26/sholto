using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>See <see cref="IMemoryPointSaver"/>. The app shows a new point at once under a provisional id below zero, and
/// gives it the library's id when the save returns; only that one is worth answering with.</summary>
public sealed class MemoryPointSaver(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : IMemoryPointSaver
{
    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolOutcome Save(int deck, string? name, CueColour? colour, string alreadySaved, Origin origin)
    {
        var before = _snapshot.Deck(deck).MemoryPoints.Select(point => point.Id).ToHashSet();
        _sender.Send(new AddMarker(deck, origin));
        // The app publishes the new point while the Command is sent, so it is already in the snapshot here.
        if (Find(deck, point => !before.Contains(point.Id)) is not { } added)
            return new ToolOutcome(_replies.Error($"the app saved nothing: {alreadySaved}, or the track's cues are not ready yet"));

        // The app takes the provisional id too, and passes the edit on under the real one.
        if (name is not null || colour is not null)
            _sender.Send(new UpdateMemoryPoint(deck, added with { Name = name, Colour = colour ?? added.Colour }, origin));

        return new ToolOutcome(() => Confirmed(deck, added) is not null, TimeSpan.FromSeconds(_options.CueSaveWaitSeconds),
            _ => Answer(deck, added));
    }

    private ToolResult Answer(int deck, MemoryPoint added)
    {
        if (Confirmed(deck, added) is { } saved) return _replies.Deck(deck, SetNote(saved));
        return Find(deck, point => IsSamePlace(point, added)) is not null
            ? _replies.Deck(deck, $"the {added.KindName()} shows on the deck, but the library has not confirmed it yet; read get_state for its id")
            : _replies.Error($"the {added.KindName()} is no longer on deck {deck + 1}; was its track replaced?");
    }

    private string SetNote(MemoryPoint saved) => saved.EndSec is { } end
        ? string.Create(CultureInfo.InvariantCulture, $"saved loop {saved.Id} set from {saved.StartSec:F1} s to {end:F1} s")
        : string.Create(CultureInfo.InvariantCulture, $"memory cue {saved.Id} set at {saved.StartSec:F1} s");

    private MemoryPoint? Confirmed(int deck, MemoryPoint added) => Find(deck, point => point.Id > 0 && IsSamePlace(point, added));

    // The same kind and place; the name and colour may have been changed since.
    private bool IsSamePlace(MemoryPoint point, MemoryPoint added) => point.StartSec == added.StartSec && point.EndSec == added.EndSec;

    private MemoryPoint? Find(int deck, Func<MemoryPoint, bool> matches)
    {
        foreach (var point in _snapshot.Deck(deck).MemoryPoints)
            if (matches(point)) return point;
        return null;
    }
}
