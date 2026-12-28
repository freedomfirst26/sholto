using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Decks;
using Sholto.App.Decks;
using Sholto.App.Dsp;
using Sholto.App.Library;
using Sholto.Music;

namespace Sholto.Interface.Bench.Scenario;

/// <summary>
/// Interprets the deck-level actions (load, gain, play, crossfader, wait) of a
/// <see cref="BenchScenario"/> against a set of real <see cref="Deck"/> objects. Deck-
/// level because that's the one type every host shares: <c>render</c>/<c>state</c>
/// build theirs via <see cref="Sholto.Interface.Bench.Rendering.BenchDeck"/>, and <c>headless</c>
/// drives the same type behind the core's deck sessions (backed by the same Deck class, different owner). This runner never knows
/// which.
///
/// The host-driven actions (scan, key, click, screenshot, gesture, midi, analyse, row, controller) are NOT
/// interpreted here — they need the real controller input stack and command bus (scan / gesture /
/// midi: the headless host), or a real window (key / click / screenshot: the MainUI harness),
/// which render/state never have. <see cref="OnUiAction"/> is invoked for them; hosts that can't act on
/// them leave it null and get a clear <see cref="NotSupportedException"/> instead
/// of a silent no-op.
/// </summary>
public sealed class ScenarioRunner(IReadOnlyDictionary<int, Deck> decks, ScenarioRunner.AdvanceTime advance, ICrossfadeCurve crossfade,
    IAudioFileDecoder decoder)
{
    /// <summary>Advance playback time by this much. For <c>render</c> this pulls
    /// and writes real frames through the mix router; for <c>state</c>/<c>ui</c>
    /// it just pulls each loaded deck's own frames and discards them (the same
    /// "pull, don't wait" trick <c>state</c> already used pre-scenario) so deck
    /// position moves without needing a router or a WAV file.</summary>
    public delegate void AdvanceTime(TimeSpan span);

    private readonly IReadOnlyDictionary<int, Deck> _decks = decks;
    private readonly AdvanceTime _advance = advance;
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly Dictionary<int, float> _channelGain = new();
    private readonly Dictionary<int, float> _crossfadeGain = new();

    /// <summary>Called for key/click/screenshot steps. Null hosts (render, state)
    /// get a <see cref="NotSupportedException"/> naming the action instead of
    /// silently skipping it — a scenario author needs to know their file asked
    /// for something this host cannot do, not have it vanish quietly.</summary>
    public Action<ScenarioAction>? OnUiAction { get; init; }

    /// <summary>The core's deck sessions, for a host that has a core: a "load" goes through them, or the core would not know its
    /// deck holds a track and would refuse everything that needs one. Null loads the bare deck.</summary>
    public IDecks? Sessions { get; init; }

    public void Run(BenchScenario scenario)
    {
        foreach (var action in scenario.Actions) Execute(action);
    }

    private void Execute(ScenarioAction a)
    {
        switch (a.Action)
        {
            case "load":
            {
                var deck = DeckFor(a.Deck!.Value);
                Load(a.Deck.Value, deck, a.Track!);
                _channelGain[a.Deck.Value] = (float)(a.Value ?? 1.0);
                ApplyVolume(a.Deck.Value);
                deck.Play();
                // load implicitly starts playback so a bare "load" step (no
                // explicit play step) still produces audible output — matches
                // the pre-scenario render/state CLI flags, which always played.
                break;
            }
            case "gain":
                _channelGain[a.Deck!.Value] = (float)a.Value!.Value;
                ApplyVolume(a.Deck.Value);
                break;
            case "play":
                DeckFor(a.Deck!.Value).Play();
                break;
            case "crossfader":
            {
                // Same equal-power curve as MainViewModel.Crossfader.
                crossfade.ComputeGains(a.Value!.Value, out float gainA, out float gainB);
                _crossfadeGain[1] = gainA;
                _crossfadeGain[2] = gainB;
                foreach (var deckId in _decks.Keys) ApplyVolume(deckId);
                break;
            }
            case "wait":
            {
                TimeSpan span = a.Seconds is { } s
                    ? TimeSpan.FromSeconds(s)
                    : TimeSpan.FromSeconds(new BeatRate(a.Bpm!.Value).SecondsFor(a.Beats!.Value));
                _advance(span);
                // The ui host also lets posted work land and ticks its clock; render/state have no host.
                OnUiAction?.Invoke(a);
                break;
            }
            case "scan":
            case "key":
            case "type":
            case "click":
            case "screenshot":
            case "gesture":
            case "midi":
            case "analyse":
            case "row":
            case "controller":
            case "analysing":
            case "database":
            case "dropout":
            case "frametime":
                if (OnUiAction is null)
                    throw new NotSupportedException(
                        $"scenario action \"{a.Action}\" needs a host that drives the app — render/state cannot; use the headless verb (scan/gesture/midi) or the MainUI harness (key/click/screenshot).");
                OnUiAction(a);
                break;
            default:
                // ScenarioFactory already rejects unknown actions before Run is
                // ever called, so reaching this is a parser/runner mismatch bug,
                // not a bad scenario file.
                throw new InvalidOperationException($"unhandled scenario action \"{a.Action}\" — ScenarioFactory should have rejected this");
        }
    }

    private void Load(int deckId, Deck deck, string filePath)
    {
        var samples = _decoder.Decode(filePath);
        if (Sessions is { } sessions)
            sessions.DeckFor(deckId - 1).LoadTrack(new Track(filePath, Path.GetFileNameWithoutExtension(filePath), "", TimeSpan.Zero), filePath, samples);
        else deck.Load(filePath, samples, AudioFileDecoder.TargetSampleRate);
    }

    private Deck DeckFor(int id) =>
        _decks.TryGetValue(id, out var d) ? d : throw new FormatException($"scenario references deck {id}, which this run doesn't have");

    private void ApplyVolume(int deckId)
    {
        float channel = _channelGain.GetValueOrDefault(deckId, 1.0f);
        float crossfade = _crossfadeGain.GetValueOrDefault(deckId, 1.0f);
        DeckFor(deckId).Volume = channel * crossfade;
    }
}
