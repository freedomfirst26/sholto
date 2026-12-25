using System.Globalization;
using System.Text.Json;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Playback;

namespace Sholto.Interface.Bench.Scripts;

/// <inheritdoc cref="IScriptPlayer"/>
/// <remarks>
/// Orders go to <c>IDeckPlayback</c> the way the deck's control code sends them: speed and Key lock again after every load and
/// on stems before the handover.
///
/// <para><b>End of track.</b> The SoundFlow backend never raises <c>EndOfTrack</c>; its player stops by itself when its
/// source runs out. The count in the state file is therefore of blocks a deck began playing and ended stopped.</para>
/// </remarks>
public sealed class ScriptPlayer(IScriptRigFactory rigs, IScriptSignals signals, IScriptWavReader wavs, ISeekTimeFinder seekTimes)
    : IScriptPlayer
{
    private const int SampleRate = 48000;

    private readonly IScriptRigFactory _rigs = rigs;
    private readonly IScriptSignals _signals = signals;
    private readonly IScriptWavReader _wavs = wavs;
    private readonly ISeekTimeFinder _seekTimes = seekTimes;

    public void Play(ScriptDocument script, Stream samples, Stream state)
    {
        using var rig = _rigs.Create(script.Decks, script.Channels);
        var decks = new ScriptDeck[script.Decks];
        for (int i = 0; i < decks.Length; i++) decks[i] = new ScriptDeck(rig.Deck(i));

        using var sampleWriter = new BinaryWriter(samples, System.Text.Encoding.UTF8, leaveOpen: true);
        using var stateWriter = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true);
        var buffer = new float[script.BlockFrames * script.Channels];

        foreach (var step in script.Steps)
        {
            string op = Text(step, "op");
            switch (op)
            {
                case "render":
                    Render(script, rig, decks, buffer, step.GetProperty("frames").GetInt32(), sampleWriter, stateWriter);
                    break;
                case "set_master_cue":
                    rig.SetMasterCue(Flag(step, "on"));
                    break;
                case "set_headphone_mix":
                    rig.SetHeadphoneMix(Flag(step, "set")
                        ? new HeadphoneMixGains((float)Number(step, "cue"), (float)Number(step, "master"))
                        : null);
                    break;
                default:
                    DeckOrder(script, op, step, decks[step.GetProperty("deck").GetInt32()]);
                    break;
            }
        }
    }

    private void DeckOrder(ScriptDocument script, string op, JsonElement step, ScriptDeck deck)
    {
        var playback = deck.Playback;
        switch (op)
        {
            case "load_track":
                deck.ResetStemGains();
                playback.LoadTrack(new AudioSamples(new PooledBuffer<float>(Signal(script, Source(script, Text(step, "track")))), SampleRate, 2));
                playback.SetSpeed(deck.Speed);
                playback.SetKeyLock(deck.KeyLock);
                break;
            case "switch_to_stems":
                SwitchToStems(script, step, deck);
                break;
            case "unload":
                deck.ResetStemGains();
                playback.Unload();
                break;
            case "play":
                if (Flag(step, "playing")) playback.Play();
                else playback.Pause();
                break;
            case "seek":
                Seek(playback, step.GetProperty("sample").GetInt64());
                break;
            case "set_speed":
                deck.Speed = (float)Number(step, "speed");
                playback.SetSpeed(deck.Speed);
                playback.SetTempoSpeed(deck.Speed);
                break;
            case "set_key_lock":
                deck.KeyLock = Flag(step, "on");
                playback.SetKeyLock(deck.KeyLock);
                break;
            case "set_loop":
                playback.SetLoop(Flag(step, "active")
                    ? new LoopRegion(step.GetProperty("start_sample").GetInt64(), step.GetProperty("end_sample").GetInt64())
                    : null);
                break;
            case "set_stem_gain":
                int stem = step.GetProperty("stem").GetInt32();
                deck.StemGains[stem] = (float)Number(step, "gain");
                playback.SetStemGain(stem, deck.StemGains[stem]);
                break;
            case "set_master_gain":
                playback.SetMasterGain((float)Number(step, "gain"));
                break;
            case "set_cue":
                playback.SetCue(Flag(step, "on"));
                break;
            case "set_effect_param":
                playback.SetEffectParam(Text(step, "effect"), step.GetProperty("param").GetInt32(), Number(step, "value"));
                break;
            case "set_effect_tempo":
                playback.SetEffectTempo(Number(step, "bpm"), includeEcho: true);
                break;
            case "set_grid":
                double? anchor = Flag(step, "has_grid") ? Number(step, "anchor_sec") : null;
                playback.SetGrid(anchor, Number(step, "beat_period_sec"));
                break;
            case "reset_effect":
                string effect = Text(step, "effect");
                playback.ResetEffect(effect == "all" ? null : effect);
                break;
            default:
                throw new InvalidDataException($"unknown op '{op}'");
        }
    }

    private void SwitchToStems(ScriptDocument script, JsonElement step, ScriptDeck deck)
    {
        var playback = deck.Playback;
        var source = Source(script, Text(step, "stems"));
        var parts = source.GetProperty("parts").EnumerateArray().Select(part => Signal(script, part)).ToArray();
        if (parts.Length != 4) throw new InvalidDataException("a stems source has four parts");

        // The backend decides for itself from whether the deck is playing; a script that says otherwise asks for
        // something this seam cannot do.
        if (Flag(step, "now") == playback.IsPlaying)
            throw new InvalidDataException("switch_to_stems: 'now' must be true exactly when the deck is not playing");

        // Stems over stems is a new mix: every gain starts again. Over a track, gains already asked for are kept.
        if (playback.HasStems) deck.ResetStemGains();
        var stems = new StemSamples(parts[0], parts[1], parts[2], parts[3]);
        var prepared = playback.PrepareStems(stems);
        prepared.SetSpeed(deck.Speed);
        prepared.SetKeyLock(deck.KeyLock);
        for (int i = 0; i < deck.StemGains.Length; i++) prepared.SetGain(i, deck.StemGains[i]);
        playback.SwitchToStems(prepared, stems);
    }

    private void Seek(IDeckPlayback playback, long sample)
    {
        long length = playback.LengthSamples;
        if (!playback.IsLoaded || length < 2) return;
        // The player's own clamp: the last frame.
        long target = Math.Min(sample, length - 2);
        playback.Seek(_seekTimes.Find(target, (float)playback.DurationSeconds, length));
    }

    private void Render(ScriptDocument script, IScriptRig rig, ScriptDeck[] decks, float[] buffer, int frames,
        BinaryWriter samples, BinaryWriter state)
    {
        while (frames > 0)
        {
            int block = Math.Min(frames, script.BlockFrames);
            var span = buffer.AsSpan(0, block * script.Channels);
            foreach (var deck in decks) deck.WasPlaying = deck.Playback.IsPlaying;

            rig.Render(span, script.Channels);

            foreach (float sample in span) samples.Write(sample);
            foreach (var deck in decks)
            {
                var playback = deck.Playback;
                bool playing = playback.IsPlaying;
                if (deck.WasPlaying && !playing) deck.EndsOfTrack++;
                state.Write((double)playback.PositionSamples);
                state.Write(playing ? 1.0 : 0.0);
                state.Write(!playback.IsLoaded ? 0.0 : playback.HasStems ? 2.0 : 1.0);
                state.Write((double)deck.EndsOfTrack);
                state.Write((double)playback.TakePostFaderPeak());
            }
            frames -= block;
        }
    }

    private JsonElement Source(ScriptDocument script, string name) =>
        script.Sources.TryGetValue(name, out var source) ? source : throw new InvalidDataException($"no source named '{name}'");

    private float[] Signal(ScriptDocument script, JsonElement source)
    {
        string kind = Text(source, "kind");
        // A file's length is its own; only the generators are told one. A relative path is relative to the script.
        if (kind == "wav") return _wavs.Read(Path.Combine(script.Folder, Text(source, "path")));
        int frames = source.GetProperty("frames").GetInt32();
        return kind switch
        {
            "tones" => _signals.Tones(source.GetProperty("seed").GetUInt32(), frames,
                [.. source.GetProperty("partials").EnumerateArray()
                    .Select(p => new ScriptPartial(p.GetProperty("hz").GetInt32(), (float)Number(p, "amp")))],
                (float)Number(source, "noise")),
            "noise" => _signals.Noise(source.GetProperty("seed").GetUInt32(), frames, (float)Number(source, "amp")),
            "clicks" => _signals.Clicks(Number(source, "bpm"), frames, (float)Number(source, "amp")),
            "silence" => _signals.Silence(frames),
            _ => throw new InvalidDataException($"unknown source kind '{kind}'"),
        };
    }

    private string Text(JsonElement element, string name) =>
        element.GetProperty(name).GetString() ?? throw new InvalidDataException($"'{name}' is null");

    private bool Flag(JsonElement element, string name) => element.GetProperty(name).GetBoolean();

    // A number that may be not-a-number or infinite is written as a string.
    private double Number(JsonElement element, string name)
    {
        var value = element.GetProperty(name);
        if (value.ValueKind != JsonValueKind.String) return value.GetDouble();
        return value.GetString() switch
        {
            "nan" => double.NaN,
            "inf" => double.PositiveInfinity,
            "-inf" => double.NegativeInfinity,
            var other => throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture, $"'{name}' is not a number: {other}")),
        };
    }
}
