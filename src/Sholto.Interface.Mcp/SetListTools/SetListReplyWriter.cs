using System.Globalization;
using System.Text.Json;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.Replies;

namespace Sholto.Interface.Mcp.SetListTools;

/// <inheritdoc cref="ISetListReplyWriter"/>
public sealed class SetListReplyWriter : ISetListReplyWriter
{
    private const int PercentDecimals = 2;
    private const int SecondsDecimals = 1;

    public void Write(Utf8JsonWriter json, SetListDetail detail)
    {
        json.WriteString("set_id", detail.Id);
        json.WriteString("name", detail.Name);
        json.WriteNumber("revision", detail.Revision);
        json.WriteStartArray("songs");
        foreach (var song in detail.Songs) WriteSong(json, song);
        json.WriteEndArray();
        json.WriteNumber("joins_ready", detail.Songs.Count(song => song.ToNext?.State == JoinState.Ready));
        json.WriteNumber("joins_total", Math.Max(0, detail.Songs.Count - 1));
        json.WriteRoundedTo("played_seconds", detail.PlayedSeconds, SecondsDecimals);
        json.WriteNumber("separated_joins", detail.SeparatedJoins);
    }

    private void WriteSong(Utf8JsonWriter json, SetSong place)
    {
        var song = place.Song;
        var ready = song.State == SongProfileState.Ready;
        json.WriteStartObject();
        json.WriteString("entry_id", place.EntryId);
        json.WriteString("title", song.Title);
        json.WriteString("artist", song.Artist);
        json.WriteString("track_id", song.TrackId);
        json.WriteSnake("state", song.State);
        json.WriteRounded("bpm", ready ? song.Bpm : null);
        json.WriteString("key", song.Key?.ToCamelot());
        if (ready) json.WriteNumber("bars", song.TotalBars);
        else json.WriteNull("bars");
        WriteJoin(json, place.ToNext);
        json.WriteEndObject();
    }

    private void WriteJoin(Utf8JsonWriter json, SetJoin? join)
    {
        if (join is null)
        {
            json.WriteNull("join_to_next");
            return;
        }
        json.WriteStartObject("join_to_next");
        json.WriteSnake("state", join.State);
        if (Fix(join.State) is { } fix) json.WriteString("fix", fix);
        if (join.LengthBars > 0) WritePlan(json, join);   // 0 = nobody planned it
        json.WriteEndObject();
    }

    private void WritePlan(Utf8JsonWriter json, SetJoin join)
    {
        json.WriteNumber("leave_bar", join.FromBar);
        json.WriteNumber("enter_bar", join.ToBar);
        json.WriteNumber("length_bars", join.LengthBars);
        json.WriteString("length", join.Settings.Length == TransitionLength.Auto ? "auto" : ((int)join.Settings.Length).ToString(CultureInfo.InvariantCulture));
        json.WriteSnake("stem_move", join.Settings.StemMove);
        WriteMoving(json, "out_stems", join.Settings.Out);
        WriteMoving(json, "in_stems", join.Settings.In);
        json.WriteRoundedTo("tempo_change_percent", join.TempoChangePercent, PercentDecimals);
        if (join.VocalsOverlap is { } overlap) json.WriteBoolean("vocals_overlap", overlap);
        else json.WriteNull("vocals_overlap");
        json.WriteBoolean("leave_on_phrase_line", join.LeavesOnPhraseLine);
        json.WriteBoolean("enter_on_phrase_line", join.EntersOnPhraseLine);
        json.WriteString("note", join.Note);
    }

    /// <summary>The stems that move, as <c>set_joins</c> takes them.</summary>
    private void WriteMoving(Utf8JsonWriter json, string name, TransitionDeckSettings staying)
    {
        json.WriteStartArray(name);
        if (!staying.Drums) json.WriteStringValue("drums");
        if (!staying.Vocals) json.WriteStringValue("vocals");
        if (!staying.Instrumental) json.WriteStringValue("instrumental");
        json.WriteEndArray();
    }

    private string? Fix(JoinState state) => state switch
    {
        JoinState.SongMissing => "Bring the missing file back, or take the song out with save_set_list.",
        JoinState.NeedsAnalysis => "Run analyze_songs on the songs of this join that are not ready.",
        JoinState.Unplanned => "Plan this join with set_joins.",
        JoinState.NeedsCheck => "A beat grid changed since this was planned: check the bars and send the join again with set_joins.",
        JoinState.PastEnd => "Leave or enter earlier, or shorten the join, so it ends inside both songs.",
        JoinState.Overlaps => "Two joins overlap inside one song: move or shorten one of them.",
        JoinState.TempoTooFar => "The tempos are too far apart to match, or only one of the two songs has its BPM halved or doubled: put another song here, or ask the DJ to correct the BPM.",
        _ => null,
    };
}
