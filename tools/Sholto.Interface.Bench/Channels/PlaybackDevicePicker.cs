using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Channels;

public sealed class PlaybackDevicePicker : IPlaybackDevicePicker
{
    public DeviceInfo Pick(IEnumerable<DeviceInfo> devices, string? deviceName, int minChannels) =>
        deviceName is null
            ? devices.FirstOrDefault(d => ReportedChannels(d) >= minChannels)
            : devices.FirstOrDefault(d => string.Equals(d.Name, deviceName, StringComparison.OrdinalIgnoreCase));

    private int ReportedChannels(DeviceInfo device) =>
        device.SupportedDataFormats is { } formats && formats.Length > 0 ? formats.Max(f => (int)f.Channels) : 0;
}
