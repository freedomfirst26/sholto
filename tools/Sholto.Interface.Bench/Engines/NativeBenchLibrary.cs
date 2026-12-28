using Sholto.App.Audio.Native;
using Sholto.App.Audio.Timing;

namespace Sholto.Interface.Bench.Engines;

/// <summary>The Rust engine's library as Bench uses it. A library that cannot be used is an error, never a silent fall back to
/// the C# engine: a measurement must say which engine it measured.</summary>
internal sealed class NativeBenchLibrary(INativeEngineApi api, INativeEngineConfigFactory config, AudioTimingOptions timing)
{
    private readonly INativeEngineConfigFactory _config = config;

    public INativeEngineApi Api { get; } = api;

    public AudioTimingOptions Timing { get; } = timing;

    /// <summary>The engine's configuration for <paramref name="decks"/> decks.</summary>
    /// <exception cref="InvalidOperationException">The library cannot be used; the message says why.</exception>
    public sh_engine_config Config(int decks)
    {
        if (new NativeEngineProbe(Api, _config).Refusal() is { } refusal)
            throw new InvalidOperationException($"the sound engine did not load: {refusal}");
        var made = _config.Create();
        made.deck_count = (uint)decks;
        return made;
    }
}
