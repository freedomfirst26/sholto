namespace Sholto.Interface.Bench.Channels;

public sealed record ChannelTestArguments(int Channel, string? DeviceName, double Seconds, bool Exclusive);
