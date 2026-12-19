namespace Sholto.App.Audio.TimeStretch;

/// <summary>Builds one <see cref="IKeyLockStretcher"/> per playback provider.</summary>
public interface IKeyLockStretcherFactory
{
    IKeyLockStretcher Create();
}
