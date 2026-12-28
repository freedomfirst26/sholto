using System.Text.Json;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.App.Audio.Tests.Characterisation;

/// <summary>Every scenario script in <c>tests/golden-corpus/scripts</c> is well formed, and every case the engines are
/// compared on has one.</summary>
public sealed class ScriptCorpusTests
{
    private const string SchemaFile = "script.schema.json";

    private readonly string _folder = new RepoFolder().Combine("tests", "golden-corpus", "scripts");

    private readonly string[] _cases =
    [
        // What the golden tests cover.
        "gain-crossfade", "eq-bands", "color-filter", "echo-tail", "pad-fx", "scratch",
        // Loops, Key lock and stems.
        "stems-mutes-levels", "loop-engage-exit", "loop-halve-double", "loop-resize", "loop-wrap-crossfade",
        "loop-set-during-scratch", "loop-off-unity", "keylock-on-off", "keylock-range-edges", "keylock-stems-loop",
        "seek-declick", "handover-playing", "handover-paused", "end-of-track-forward", "end-of-track-stems", "fling-off-end",
        "reverse-into-start", "speed-clamps", "non-finite-inputs", "varispeed-ramps", "limiter-driven-hard",
        "cue-bus-four-channel", "trim-and-auto-gain", "crush-and-filter-sweep", "reset-fade-trim", "reset-fade-eq3",
        "reset-fade-echo", "reset-fade-roll", "reset-fade-crush", "reset-fade-trans", "reset-fade-reverb",
        "reset-fade-flanger", "reset-fade-filtersweep", "reset-fade-filter", "reset-all", "effect-mix", "two-decks",
        "four-decks",
    ];

    [Fact]
    public void EveryRequiredCaseHasAScript_AndNoOtherScriptExists()
    {
        var found = ScriptFiles().Select(f => Path.GetFileNameWithoutExtension(f)).Order(StringComparer.Ordinal);
        Assert.Equal(_cases.Order(StringComparer.Ordinal), found);
    }

    [Fact]
    public void EveryScriptPassesTheSchemaAndTheRules()
    {
        using var schema = JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, SchemaFile)));
        var validator = new JsonSchemaValidator(schema.RootElement);
        var rules = new ScriptRules();
        var failures = new List<string>();
        foreach (string file in ScriptFiles())
        {
            using var script = JsonDocument.Parse(File.ReadAllText(file));
            var errors = validator.Validate(script.RootElement);
            if (errors.Count == 0) errors = rules.Check(script.RootElement, Path.GetFileNameWithoutExtension(file));
            failures.AddRange(errors.Select(e => $"{Path.GetFileName(file)}: {e}"));
        }
        Assert.True(failures.Count == 0, string.Join('\n', failures));
    }

    [Theory]
    [InlineData("""{ "op": "set_speed", "deck": 0 }""")]
    [InlineData("""{ "op": "set_speed", "deck": 0, "speed": 1, "extra": 1 }""")]
    [InlineData("""{ "op": "warp", "deck": 0 }""")]
    [InlineData("""{ "op": "set_speed", "deck": 9, "speed": 1 }""")]
    public void AWrongStepIsRejected(string step)
    {
        using var schema = JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, SchemaFile)));
        using var script = JsonDocument.Parse(
            $$"""
            { "version": 1, "name": "x", "description": "x", "level": "exact", "decks": 1, "channels": 2,
              "block_frames": 512, "sources": {}, "steps": [ {{step}} ] }
            """);

        Assert.NotEmpty(new JsonSchemaValidator(schema.RootElement).Validate(script.RootElement));
    }

    private IEnumerable<string> ScriptFiles() =>
        Directory.EnumerateFiles(_folder, "*.json").Where(f => Path.GetFileName(f) != SchemaFile);
}
