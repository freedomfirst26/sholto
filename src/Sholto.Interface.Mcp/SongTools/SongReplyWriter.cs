using System.Text.Json;
using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.Replies;
using Sholto.Interface.Mcp.SetListTools;

namespace Sholto.Interface.Mcp.SongTools;

/// <inheritdoc cref="ISongReplyWriter"/>
/// <remarks>A song that is not ready has only its id and state.</remarks>
public sealed class SongReplyWriter : ISongReplyWriter
{
    private const string VocalsNotKnown = "not known until the song has been on a deck with stems";

    public void Write(Utf8JsonWriter json, SongProfile song)
    {
        json.WriteStartObject();
        json.WriteString("track_id", song.TrackId);
        json.WriteSnake("state", song.State);
        if (song.State == SongProfileState.Ready) WriteAnalysis(json, song);
        json.WriteEndObject();
    }

    private void WriteAnalysis(Utf8JsonWriter json, SongProfile song)
    {
        json.WriteString("title", song.Title);
        json.WriteRounded("bpm", song.Bpm);
        json.WriteString("key", song.Key?.ToCamelot());
        json.WriteNumber("bars", song.TotalBars);
        json.WriteStartObject("phrase_lines");
        json.WriteNumber("first_bar", song.PhraseGrid.PhaseBar);
        json.WriteNumber("every_bars", song.PhraseGrid.PhraseBars);
        json.WriteEndObject();
        WriteSections(json, song.Sections);
        WriteVocals(json, song.VocalBars);
    }

    private void WriteSections(Utf8JsonWriter json, IReadOnlyList<SongProfileSection> sections)
    {
        json.WriteStartArray("sections");
        foreach (var section in sections)
        {
            json.WriteStartObject();
            json.WriteSnake("kind", section.Kind);
            json.WriteNumber("start_bar", section.StartBar);
            json.WriteNumber("bars", section.Bars);
            json.WriteNumber("energy", section.Energy);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    // Null and empty differ: not known yet, or scanned and none found.
    private void WriteVocals(Utf8JsonWriter json, IReadOnlyList<BarSpan>? vocals)
    {
        if (vocals is null)
        {
            json.WriteNull("vocals");
            json.WriteString("vocals_note", VocalsNotKnown);
            return;
        }
        json.WriteStartArray("vocals");
        foreach (var span in vocals)
        {
            json.WriteStartObject();
            json.WriteNumber("start_bar", span.StartBar);
            json.WriteNumber("bars", span.Bars);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }
}
