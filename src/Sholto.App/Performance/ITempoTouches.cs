namespace Sholto.App.Performance;

public interface ITempoTouches
{
    DateTime LastAt { get; }

    void Track(DateTime now);

    void AcceptCurrent();
}
