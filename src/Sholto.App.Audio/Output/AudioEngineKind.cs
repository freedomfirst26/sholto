namespace Sholto.App.Audio.Output;

/// <summary>Which engine makes the sound.</summary>
public enum AudioEngineKind
{
    /// <summary>The C# engine, on SoundFlow.</summary>
    Managed,

    /// <summary>The Rust engine, <c>libsholto_engine.so</c>. Experimental.</summary>
    Native,
}
