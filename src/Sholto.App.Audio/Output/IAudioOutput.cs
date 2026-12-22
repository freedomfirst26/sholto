namespace Sholto.App.Audio.Output;

public interface IAudioOutput : IDisposable
{
    void Start();
    void Stop();
    bool IsRunning { get; }
}
