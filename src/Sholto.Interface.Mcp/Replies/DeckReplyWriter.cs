using System.Text.Json;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Music;

namespace Sholto.Interface.Mcp.Replies;

/// <summary>Writes one deck's state as a JSON object.</summary>
internal sealed class DeckReplyWriter
{
    private readonly string[] _stemNames = ["drums", "vocals", "instrumental"];

    public void Write(Utf8JsonWriter json, DeckSnapshot deck)
    {
        json.WriteStartObject();
        json.WriteDeckNumber("deck", deck.Index);
        json.WriteBoolean("loaded", deck.IsLoaded);
        json.WriteLower("load_state", deck.Content.LoadState);
        WriteTrack(json, deck);
        WriteTransport(json, deck);
        WriteTempo(json, deck);
        WriteMix(json, deck);
        json.WriteRounded("cue_seconds", deck.CuePoint.PositionSec);
        WriteHotCues(json, deck);
        WriteMemoryCues(json, deck);
        WriteSavedLoops(json, deck);
        WriteLoop(json, deck);
        WriteStems(json, deck);
        WriteSections(json, deck);
        json.WriteBoolean("headphone_cue", deck.HeadphoneCue);
        json.WriteEndObject();
    }

    private void WriteTrack(Utf8JsonWriter json, DeckSnapshot deck)
    {
        if (deck.Content.Track is not { } track)
        {
            json.WriteNull("track");
            return;
        }
        json.WriteStartObject("track");
        json.WriteString("title", track.Title);
        json.WriteString("artist", track.Artist);
        json.WriteString("file_path", track.FilePath);
        json.WriteRounded("duration_seconds", deck.DurationSeconds);
        json.WriteEndObject();
    }

    private void WriteTransport(Utf8JsonWriter json, DeckSnapshot deck)
    {
        var bars = new BarGrid(deck.Sections.FirstDownbeatSec, deck.Sections.BarPeriodSec);
        json.WriteBoolean("playing", deck.IsPlaying);
        json.WriteLower("play_phase", deck.Play.Phase);
        json.WriteRounded("position_seconds", deck.Frame.PlaybackSeconds);
        json.WriteRounded("position_fraction", deck.Frame.PlayPosition);
        json.WriteRounded("bar", bars.HasGrid ? bars.BarAt(deck.Frame.PlaybackSeconds) : null);
    }

    private void WriteTempo(Utf8JsonWriter json, DeckSnapshot deck)
    {
        json.WriteRounded("bpm", deck.Tempo.EffectiveBpm);
        json.WriteRounded("source_bpm", deck.Tempo.SourceBpm);
        json.WriteRounded("tempo_range_percent", deck.Tempo.TempoRange * 100);
        json.WriteString("key", deck.Content.Analysis?.Key?.Shifted(deck.KeyShift.Semitones).ToCamelot());
        json.WriteBoolean("key_lock", deck.KeyLock.On);
        if (deck.KeyShift.Semitones != 0) json.WriteNumber("key_shift_semitones", deck.KeyShift.Semitones);
    }

    private void WriteMix(Utf8JsonWriter json, DeckSnapshot deck)
    {
        json.WriteRounded("volume", deck.Volume.ChannelGain);
        json.WriteRounded("audible_gain", deck.Volume.EffectiveGain);
        json.WriteStartObject("eq");
        json.WriteRounded("low", deck.Channel?.Low);
        json.WriteRounded("mid", deck.Channel?.Mid);
        json.WriteRounded("high", deck.Channel?.High);
        json.WriteEndObject();
        json.WriteRounded("filter", deck.Channel?.Filter);
    }

    private void WriteHotCues(Utf8JsonWriter json, DeckSnapshot deck)
    {
        json.WriteStartArray("hot_cues");
        foreach (var cue in deck.HotCues)
        {
            json.WriteStartObject();
            json.WriteNumber("pad", cue.Pad + 1);
            json.WriteRounded("seconds", cue.PositionSec);
            json.WriteString("name", cue.Name);
            json.WriteLower("colour", cue.Colour);
            json.WriteLower("mode", cue.Mode);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    private void WriteMemoryCues(Utf8JsonWriter json, DeckSnapshot deck)
    {
        json.WriteStartArray("memory_cues");
        foreach (var point in deck.MemoryPoints)
        {
            if (point.IsLoop) continue;
            json.WriteStartObject();
            json.WriteNumber("id", point.Id);
            json.WriteRounded("seconds", point.StartSec);
            json.WriteString("name", point.Name);
            json.WriteLower("colour", point.Colour);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    private void WriteSavedLoops(Utf8JsonWriter json, DeckSnapshot deck)
    {
        json.WriteStartArray("saved_loops");
        foreach (var point in deck.MemoryPoints)
        {
            if (!point.IsLoop) continue;
            json.WriteStartObject();
            json.WriteNumber("id", point.Id);
            json.WriteRounded("start_seconds", point.StartSec);
            json.WriteRounded("end_seconds", point.EndSec);
            json.WriteString("name", point.Name);
            json.WriteLower("colour", point.Colour);
            json.WriteBoolean("active", point.IsActiveLoop);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    private void WriteLoop(Utf8JsonWriter json, DeckSnapshot deck)
    {
        json.WriteStartObject("loop");
        json.WriteBoolean("active", deck.Loop.Active);
        json.WriteRounded("start_seconds", deck.Loop.StartSec);
        json.WriteRounded("end_seconds", deck.Loop.EndSec);
        json.WriteEndObject();
    }

    private void WriteStems(Utf8JsonWriter json, DeckSnapshot deck)
    {
        json.WriteStartObject("stems");
        json.WriteBoolean("ready", deck.Content.Analysis?.HasStems == true);
        for (var stem = 0; stem < _stemNames.Length; stem++)
        {
            json.WriteStartObject(_stemNames[stem]);
            json.WriteBoolean("muted", deck.StemMuted[stem]);
            json.WriteRounded("level", deck.StemLevel[stem]);
            json.WriteEndObject();
        }
        json.WriteEndObject();
    }

    private void WriteSections(Utf8JsonWriter json, DeckSnapshot deck)
    {
        var bars = new BarGrid(deck.Sections.FirstDownbeatSec, deck.Sections.BarPeriodSec);
        json.WriteStartArray("sections");
        foreach (var section in deck.Sections.Sections)
        {
            json.WriteStartObject();
            json.WriteLower("kind", section.Kind);
            json.WriteNumber("start_bar", section.StartBar);
            json.WriteNumber("bars", section.Bars);
            json.WriteRounded("start_seconds", bars.SecondsAt(section.StartBar));
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }
}
