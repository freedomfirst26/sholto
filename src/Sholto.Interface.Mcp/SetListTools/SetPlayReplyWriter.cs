using System.Text.Json;
using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.Replies;

namespace Sholto.Interface.Mcp.SetListTools;

/// <inheritdoc cref="ISetPlayReplyWriter"/>
/// <remarks>A deck is written only beside the song it holds: with no song the event's deck number means nothing.</remarks>
public sealed class SetPlayReplyWriter : ISetPlayReplyWriter
{
    private const int NoDeck = -1;

    public void Write(Utf8JsonWriter json, SetPlayChanged play)
    {
        json.WriteId("set_id", play.SetListId);
        json.WriteSnake("stage", play.Stage);
        json.WriteSnake("reason", play.Reason);
        json.WriteId("current_entry_id", play.CurrentEntryId);
        json.WriteDeckNumber("current_deck", play.CurrentEntryId == Guid.Empty ? NoDeck : play.CurrentDeck);
        json.WriteId("next_entry_id", play.NextEntryId);
        json.WriteDeckNumber("next_deck", play.NextEntryId == Guid.Empty ? NoDeck : play.NextDeck);
        json.WriteNumber("bars_to_go", play.BarsToGo);
    }
}
