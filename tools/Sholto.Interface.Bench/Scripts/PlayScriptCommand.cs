namespace Sholto.Interface.Bench.Scripts;

/// <summary><c>play-script &lt;script.json | folder&gt; --out &lt;dir&gt; [--engine managed|native]</c>: writes
/// <c>&lt;name&gt;.f32</c> and <c>&lt;name&gt;.state.f64</c> into the output folder (format:
/// docs/plans/rust-engine/frozen/script-format.md). Given a folder, plays every script in it; one that fails leaves no files and
/// does not stop the others.</summary>
public sealed class PlayScriptCommand(IScriptReader reader, IScriptPlayer player, TextWriter output) : IPlayScriptCommand
{
    private const string SchemaFile = "script.schema.json";
    private const string Usage = "usage: play-script <script.json | folder> --out <dir> [--engine managed|native]";

    private readonly IScriptReader _reader = reader;
    private readonly IScriptPlayer _player = player;
    private readonly TextWriter _output = output;

    public int Run(string[] args)
    {
        string? input = null, outDir = null;
        string engine = "managed";
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--out" && i + 1 < args.Length) outDir = args[++i];
            else if (args[i] == "--engine" && i + 1 < args.Length) engine = args[++i];
            else if (input is null && !args[i].StartsWith("--", StringComparison.Ordinal)) input = args[i];
            else throw new ArgumentException(Usage);
        }
        if (input is null || outDir is null) throw new ArgumentException(Usage);

        if (engine == "native")
        {
            _output.WriteLine("play-script: the native engine is not available here; use sholto-engine-cli for it");
            return 1;
        }
        if (engine != "managed") throw new ArgumentException(Usage);

        string[] scripts = Directory.Exists(input)
            ? [.. Directory.GetFiles(input, "*.json")
                .Where(f => Path.GetFileName(f) != SchemaFile)
                .Order(StringComparer.Ordinal)]
            : [input];
        if (scripts.Length == 0) throw new ArgumentException($"no scripts in {input}");

        Directory.CreateDirectory(outDir);
        var failed = new List<string>();
        foreach (string script in scripts)
        {
            string name = Path.GetFileNameWithoutExtension(script);
            string samples = Path.Combine(outDir, name + ".f32");
            string state = Path.Combine(outDir, name + ".state.f64");
            try
            {
                Play(script, samples, state);
                _output.WriteLine($"ok {name}");
            }
            catch (Exception ex)
            {
                File.Delete(samples);
                File.Delete(state);
                failed.Add(name);
                _output.WriteLine($"FAILED {name}: {ex}");
            }
        }

        _output.WriteLine($"played {scripts.Length - failed.Count} of {scripts.Length} scripts into {outDir}");
        if (failed.Count > 0) _output.WriteLine($"failed: {string.Join(' ', failed)}");
        return failed.Count == 0 ? 0 : 1;
    }

    private void Play(string path, string samplesPath, string statePath)
    {
        var script = _reader.Read(path);
        using var samples = File.Create(samplesPath);
        using var state = File.Create(statePath);
        _player.Play(script, samples, state);
    }
}
