namespace Sholto.App.Setup.Gpu;

/// <summary>Checks that every GPU pack pin still downloads and matches its checksum.</summary>
public interface IGpuPinChecker
{
    /// <summary>True when every pin resolved and matched.</summary>
    Task<bool> CheckAsync(CancellationToken ct);
}
