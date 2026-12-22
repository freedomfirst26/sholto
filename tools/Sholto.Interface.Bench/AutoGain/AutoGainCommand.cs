using System.Globalization;
using System.Text.Json;
using Sholto.App.Analysis.Analyzers.Loudness;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Decks;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Bench.Sound;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.AutoGain;

/// <inheritdoc cref="IAutoGainCommand"/>
/// <remarks>The pieces are the app's own: the decoder, <see cref="LoudnessAnalyzer"/>, <see cref="AutoGainLevel"/> at
/// the default <see cref="AutoGainOptions"/>, and a deck built through the app's effect chain, whose TRIM effect gets
/// the auto gain exactly as <c>DeckAutoGain</c> sets it. The output is measured by ffmpeg, not by Sholto's analyser, so
/// the check does not grade its own homework.</remarks>
public sealed class AutoGainCommand(
    IAudioFileDecoder decoder,
    ILoudnessAnalyzer loudness,
    IAutoGainLevel level,
    IBenchDeck benchDeck,
    IOfflineRenderer renderer,
    ISoundMeter meter,
    TextWriter output) : IAutoGainCommand
{
    // The proof's pass mark, from the feature's acceptance criterion.
    private const double PassSpreadLu = 1.0;
    private const double DefaultSeconds = 20;
    private const int BadArguments = 1;
    private const int ProofFailed = 2;

    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly ILoudnessAnalyzer _loudness = loudness;
    private readonly IAutoGainLevel _level = level;
    private readonly IBenchDeck _benchDeck = benchDeck;
    private readonly IOfflineRenderer _renderer = renderer;
    private readonly ISoundMeter _meter = meter;
    private readonly TextWriter _output = output;
    private readonly JsonSerializerOptions _json = new() { WriteIndented = true };

    public int Run(string[] args)
    {
        var opt = new Dictionary<string, string>();
        for (int i = 0; i + 1 < args.Length; i += 2)
            if (args[i].StartsWith("--", StringComparison.Ordinal)) opt[args[i][2..]] = args[i + 1];
        if (!opt.TryGetValue("track", out var track1) || !opt.TryGetValue("track2", out var track2) || !opt.TryGetValue("out-dir", out var outDir))
        {
            Console.Error.WriteLine($"usage: autogain --track <a> --track2 <b> --out-dir <dir> [--duration {DefaultSeconds}]");
            return BadArguments;
        }
        double seconds = opt.TryGetValue("duration", out var duration)
            ? double.Parse(duration, CultureInfo.InvariantCulture)
            : DefaultSeconds;
        Directory.CreateDirectory(outDir);

        var results = new[] { Prove(track1, 1, outDir, seconds), Prove(track2, 2, outDir, seconds) };
        double? spreadOff = Spread(results[0].OutputLufsOff, results[1].OutputLufsOff);
        double? spreadOn = Spread(results[0].OutputLufsOn, results[1].OutputLufsOn);
        bool pass = spreadOn is { } s && s <= PassSpreadLu;
        _output.WriteLine(JsonSerializer.Serialize(new { tracks = results, spreadOffLu = spreadOff, spreadOnLu = spreadOn, passMarkLu = PassSpreadLu, pass }, _json));
        return pass ? 0 : ProofFailed;
    }

    private AutoGainTrackResult Prove(string track, int index, string outDir, double seconds)
    {
        var samples = _decoder.Decode(track);
        double? analysed = _loudness.Measure(samples, AudioFileDecoder.TargetChannels, AudioFileDecoder.TargetSampleRate);
        double gainDb = analysed is { } lufs ? _level.GainDbFor(lufs) : 0.0;
        var off = Render(track, 0.0, Path.Combine(outDir, $"track{index}-auto-gain-off.wav"), seconds);
        var on = Render(track, gainDb, Path.Combine(outDir, $"track{index}-auto-gain-on.wav"), seconds);
        return new AutoGainTrackResult(track, Round(analysed), Math.Round(gainDb, 2), Round(off), Round(on));
    }

    private double? Render(string track, double autoGainDb, string wavPath, double seconds)
    {
        var engine = _benchDeck.CreateEngine();
        var deck = _benchDeck.LoadAndPlay(engine, track, 1f);
        try
        {
            ((IDeckEffects)deck).SetParam(TrimEffect.EffectKey, TrimEffect.AutoGainParamId, autoGainDb);
            var format = new AudioFormat { SampleRate = AudioFileDecoder.TargetSampleRate, Channels = AudioFileDecoder.TargetChannels, Format = SampleFormat.F32 };
            _renderer.Render([deck], engine, format, TimeSpan.FromSeconds(seconds), wavPath);
        }
        finally { deck.Unload(); }
        return _meter.Measure(wavPath).Loudness.IntegratedLufs;
    }

    private double? Spread(double? a, double? b) => a is { } x && b is { } y ? Math.Round(Math.Abs(x - y), 2) : null;

    private double? Round(double? v) => v is { } x ? Math.Round(x, 2) : null;
}
