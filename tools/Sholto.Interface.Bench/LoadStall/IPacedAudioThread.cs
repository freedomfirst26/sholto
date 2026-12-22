namespace Sholto.Interface.Bench.LoadStall;

public interface IPacedAudioThread : IDisposable
{
    long AllocatedBytes { get; }

    void Start();

    void Stop();
}
