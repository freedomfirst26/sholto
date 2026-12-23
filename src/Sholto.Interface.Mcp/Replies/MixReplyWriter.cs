using System.Text.Json;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.Snapshot;

namespace Sholto.Interface.Mcp.Replies;

/// <summary>Writes the state that belongs to no one deck, each part as a named member.</summary>
internal sealed class MixReplyWriter
{
    private const int NoDeck = -1;

    public void WriteMixer(Utf8JsonWriter json, MixSnapshot mix)
    {
        json.WriteStartObject("mixer");
        json.WriteRounded("crossfader", mix.Crossfader.Position);
        json.WriteLower("magnet", mix.Magnet.Link);
        json.WriteEndObject();
    }

    public void WriteBeatFx(Utf8JsonWriter json, MixSnapshot mix)
    {
        var fx = mix.BeatFx;
        json.WriteStartObject("beat_fx");
        json.WriteString("effect", fx.EffectId ?? "");   // null until the first event
        json.WriteString("name", fx.EffectName ?? "");
        json.WriteBoolean("on", fx.On);
        json.WriteRounded("level", fx.Level);
        json.WriteRounded("beats", fx.Beats);
        json.WriteLower("channel", fx.Channel);
        json.WriteNumber("index", fx.Index);
        json.WriteNumber("count", fx.Count);
        json.WriteEndObject();
    }

    public void WriteTransition(Utf8JsonWriter json, MixSnapshot mix)
    {
        var transition = mix.Transition;
        var idle = transition.Stage == TransitionStage.Idle;
        json.WriteStartObject("transition");
        json.WriteBoolean("enabled", mix.PhraseTransitionsOn);
        json.WriteLower("stage", transition.Stage);
        json.WriteDeckNumber("from_deck", idle ? NoDeck : transition.FromDeck);
        json.WriteDeckNumber("to_deck", idle ? NoDeck : transition.ToDeck);
        json.WriteNumber("bars_to_go", transition.BarsToGo);
        json.WriteNumber("beats_to_go", transition.BeatsToGo);
        json.WriteLower("refusal", transition.Why);
        json.WriteEndObject();
    }

    public void WriteLoadConfirm(Utf8JsonWriter json, MixSnapshot mix)
    {
        var confirm = mix.LoadConfirm;
        json.WriteStartObject("load_confirm");
        json.WriteBoolean("pending", confirm.Pending);
        json.WriteDeckNumber("deck", confirm.Pending ? confirm.Deck : NoDeck);
        json.WriteString("incoming", confirm.IncomingTitle);
        json.WriteString("playing", confirm.PlayingTitle);
        json.WriteEndObject();
    }

    public void WriteLibrary(Utf8JsonWriter json, MixSnapshot mix)
    {
        json.WriteStartObject("library");
        json.WriteNumber("selected_index", mix.Selection.Index);
        json.WriteEndObject();
    }
}
