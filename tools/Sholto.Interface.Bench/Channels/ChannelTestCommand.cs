using System.Text.Json;
using SoundFlow.Backends.MiniAudio.Devices;
using SoundFlow.Backends.MiniAudio.Enums;
using SoundFlow.Enums;
using SoundFlow.Structs;
using Sholto.App.Audio.Decoding;

namespace Sholto.Interface.Bench.Channels;

/// <summary>
/// Plays a tone on one channel of the controller's 4-channel output, so a listener can tell which socket each channel
/// reaches (1 master L, 2 master R, 3 phones L, 4 phones R when the endpoint passes them through). It opens the device
/// the way the app does (4 channels, F32, 48 kHz, 20 ms x 3 periods) on its own MiniAudio engine, shared mode unless
/// <c>--exclusive</c>.
/// </summary>
/// <param name="arguments">Reads the command line.</param>
/// <param name="engines">Builds the engine the device is opened on.</param>
/// <param name="devices">Picks the device to play on.</param>
/// <param name="toneFactory">Builds the tone component for the chosen channel.</param>
/// <param name="output">Where the JSON result goes.</param>
public sealed class ChannelTestCommand(IChannelTestArgumentsFactory arguments, IPlaybackEngineFactory engines, IPlaybackDevicePicker devices,
    ISingleChannelToneFactory toneFactory, TextWriter output) : IChannelTestCommand
{
    private const int Channels = 4;
    private const uint PeriodMs = 20;
    private const uint Periods = 3;
    private const int BadArguments = 2;

    private readonly IChannelTestArgumentsFactory _arguments = arguments;
    private readonly IPlaybackEngineFactory _engines = engines;
    private readonly IPlaybackDevicePicker _devices = devices;
    private readonly ISingleChannelToneFactory _toneFactory = toneFactory;
    private readonly TextWriter _output = output;
    private readonly JsonSerializerOptions _json = new() { WriteIndented = true };

    public int Run(string[] args)
    {
        var (channel, deviceName, seconds, exclusive) = _arguments.Create(args);
        if (channel is < 1 or > Channels)
        {
            Console.Error.WriteLine("channel-test: --channel must be 1, 2, 3 or 4");
            return BadArguments;
        }

        using var engine = _engines.Create();
        engine.UpdateAudioDevicesInfo();
        var device = _devices.Pick(engine.PlaybackDevices, deviceName, Channels);
        if (device.Name is null)
        {
            Console.Error.WriteLine(deviceName is null
                ? "channel-test: no playback device reports 4 or more channels"
                : $"channel-test: no playback device named '{deviceName}'");
            return BadArguments;
        }

        var shareMode = exclusive ? ShareMode.Exclusive : ShareMode.Shared;
        var format = new AudioFormat { SampleRate = AudioFileDecoder.TargetSampleRate, Channels = Channels, Format = SampleFormat.F32 };
        var config = new MiniAudioDeviceConfig
        {
            PeriodSizeInMilliseconds = PeriodMs,
            Periods = Periods,
            Playback = new DeviceSubConfig { ShareMode = shareMode },
        };

        using var playback = engine.InitializePlaybackDevice(device, format, config);
        playback.MasterMixer.AddComponent(_toneFactory.Create(engine, format, channel - 1));
        playback.Start();
        _output.WriteLine(JsonSerializer.Serialize(
            new { device = device.Name, channel, openedChannels = Channels, shareMode = shareMode.ToString() }, _json));
        Thread.Sleep(TimeSpan.FromSeconds(seconds));
        playback.Stop();
        return 0;
    }
}
