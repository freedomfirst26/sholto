namespace Sholto.Interface.Bench.Channels;

public interface IChannelTestArgumentsFactory
{
    ChannelTestArguments Create(string[] args);
}
