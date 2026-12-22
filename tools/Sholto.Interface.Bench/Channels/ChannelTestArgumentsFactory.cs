using System.Globalization;

namespace Sholto.Interface.Bench.Channels;

public sealed class ChannelTestArgumentsFactory : IChannelTestArgumentsFactory
{
    private const double DefaultSeconds = 3;

    public ChannelTestArguments Create(string[] args)
    {
        int channel = 0;
        string? deviceName = null;
        double seconds = DefaultSeconds;
        bool exclusive = false;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--channel" when i + 1 < args.Length:
                    if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out channel)) channel = 0;
                    break;
                case "--device" when i + 1 < args.Length:
                    deviceName = args[++i];
                    break;
                case "--seconds" when i + 1 < args.Length:
                    seconds = double.Parse(args[++i], CultureInfo.InvariantCulture);
                    break;
                case "--exclusive":
                    exclusive = true;
                    break;
                default:
                    throw new ArgumentException($"channel-test: unexpected argument '{args[i]}'");
            }
        }

        return new ChannelTestArguments(channel, deviceName, seconds, exclusive);
    }
}
