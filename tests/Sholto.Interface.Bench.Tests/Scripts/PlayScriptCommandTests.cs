using Sholto.Interface.Bench.Scripts;

namespace Sholto.Interface.Bench.Tests.Scripts;

/// <summary><c>play-script</c> over the C# engine. No sound device is opened.</summary>
public sealed class PlayScriptCommandTests : IDisposable
{
    private const string Script = """
        {
          "version": 1, "name": "small", "description": "Stems, a loop, an echo, a seek and the cue bus.",
          "level": "exact", "decks": 2, "channels": 4, "block_frames": 512,
          "sources": {
            "a": {"kind": "tones", "seed": 1, "frames": 24000, "partials": [{"hz": 110, "amp": 0.22}], "noise": 0.01},
            "s": {"kind": "stems", "parts": [
              {"kind": "clicks", "bpm": 128, "frames": 24000, "amp": 0.5}, {"kind": "noise", "seed": 3, "frames": 24000, "amp": 0.05},
              {"kind": "silence", "frames": 24000}, {"kind": "noise", "seed": 4, "frames": 24000, "amp": 0.05}]}
          },
          "steps": [
            {"op": "load_track", "deck": 0, "track": "a"},
            {"op": "load_track", "deck": 1, "track": "a"},
            {"op": "switch_to_stems", "deck": 0, "stems": "s", "now": true},
            {"op": "play", "deck": 0, "playing": true},
            {"op": "set_loop", "deck": 0, "active": true, "start_sample": 2000, "end_sample": 6000},
            {"op": "set_effect_tempo", "deck": 0, "bpm": 128.0},
            {"op": "set_effect_param", "deck": 0, "effect": "echo", "param": 0, "value": 1},
            {"op": "set_cue", "deck": 1, "on": true},
            {"op": "render", "frames": 4800},
            {"op": "seek", "deck": 1, "sample": 13350},
            {"op": "render", "frames": 100},
            {"op": "play", "deck": 1, "playing": true},
            {"op": "render", "frames": 24000}
          ]
        }
        """;

    // 4800 + 100 + 24000 frames in blocks of 512, each render starting a new block.
    private const int Frames = 28_900;
    private const int Blocks = 10 + 1 + 47;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sholto-play-script-" + Guid.NewGuid().ToString("N"));
    private readonly StringWriter _output = new();
    private readonly IPlayScriptCommand _command;

    public PlayScriptCommandTests()
    {
        Directory.CreateDirectory(_folder);
        _command = new PlayScriptCommandFactory(new RecordingLogFactory()).Create(_output);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void TwoRuns_GiveIdenticalBytes_OfTheSizesTheFormatSays()
    {
        string script = Write("small.json", Script);
        string first = Path.Combine(_folder, "first");
        string second = Path.Combine(_folder, "second");

        Assert.Equal(0, _command.Run([script, "--out", first]));
        Assert.Equal(0, _command.Run([script, "--out", second]));

        byte[] samples = File.ReadAllBytes(Path.Combine(first, "small.f32"));
        byte[] state = File.ReadAllBytes(Path.Combine(first, "small.state.f64"));
        Assert.Equal(Frames * 4 * sizeof(float), samples.Length);
        Assert.Equal(Blocks * 2 * 5 * sizeof(double), state.Length);
        Assert.Contains(samples, b => b != 0);
        Assert.Equal(samples, File.ReadAllBytes(Path.Combine(second, "small.f32")));
        Assert.Equal(state, File.ReadAllBytes(Path.Combine(second, "small.state.f64")));
    }

    [Fact]
    public void TheState_SaysWhereASeekLanded_AndThatATrackRanOut()
    {
        string script = Write("small.json", Script);

        Assert.Equal(0, _command.Run([script, "--out", _folder]));

        byte[] bytes = File.ReadAllBytes(Path.Combine(_folder, "small.state.f64"));
        double Value(int block, int deck, int field) => BitConverter.ToDouble(bytes, ((block * 2 + deck) * 5 + field) * sizeof(double));
        // Block 10 is the one after the seek, deck 1 still paused.
        Assert.Equal(13350, Value(10, 1, 0));
        Assert.Equal(0, Value(10, 1, 1));
        Assert.Equal(1, Value(10, 1, 2));
        Assert.Equal(2, Value(10, 0, 2));
        // By the last block deck 1 has played off its end, once.
        Assert.Equal(0, Value(Blocks - 1, 1, 1));
        Assert.Equal(1, Value(Blocks - 1, 1, 3));
    }

    [Fact]
    public void AFolder_PlaysEveryScript_SkipsTheSchema_AndReportsAFailure()
    {
        Write("small.json", Script);
        Write("script.schema.json", "{}");
        Write("broken.json", """{ "version": 2 }""");
        string outDir = Path.Combine(_folder, "out");

        Assert.Equal(1, _command.Run([_folder, "--out", outDir]));

        Assert.Equal(["small.f32", "small.state.f64"],
            Directory.GetFiles(outDir).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal));
        Assert.Contains("FAILED broken", _output.ToString());
        Assert.Contains("played 1 of 2 scripts", _output.ToString());
    }

    [Fact]
    public void TheNativeEngine_IsReportedAsNotAvailable()
    {
        string script = Write("small.json", Script);

        Assert.Equal(1, _command.Run([script, "--out", _folder, "--engine", "native"]));

        Assert.Contains("not available", _output.ToString());
        Assert.False(File.Exists(Path.Combine(_folder, "small.f32")));
    }

    private string Write(string name, string text)
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllText(path, text);
        return path;
    }
}
