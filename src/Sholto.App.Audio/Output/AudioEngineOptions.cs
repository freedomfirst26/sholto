namespace Sholto.App.Audio.Output;

/// <summary>The choice of sound engine, supplied via <c>IOptions&lt;AudioEngineOptions&gt;</c>.</summary>
public sealed class AudioEngineOptions
{
    /// <summary>The Host sets <see cref="AudioEngineKind.Native"/> from <c>SHOLTO_AUDIO_ENGINE=native</c>. Without the
    /// variable the saved choice in Settings decides. When the library cannot be used, the C# engine plays instead.</summary>
    public AudioEngineKind Engine { get; set; } = AudioEngineKind.Managed;

    /// <summary>The variable is set, so <see cref="Engine"/> wins over the saved choice.</summary>
    public bool SetByVariable { get; set; }
}
