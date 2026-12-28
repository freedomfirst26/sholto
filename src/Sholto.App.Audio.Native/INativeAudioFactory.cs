namespace Sholto.App.Audio.Native;

/// <summary>Tries to set up the native engine; see <see cref="NativeAudioFactory"/>.</summary>
public interface INativeAudioFactory
{
    NativeAudioSelection Create();
}
