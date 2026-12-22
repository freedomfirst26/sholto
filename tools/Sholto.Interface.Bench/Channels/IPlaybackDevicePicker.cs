using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Channels;

public interface IPlaybackDevicePicker
{
    DeviceInfo Pick(IEnumerable<DeviceInfo> devices, string? deviceName, int minChannels);
}
