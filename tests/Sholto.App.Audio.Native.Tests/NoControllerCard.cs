using Sholto.App.Audio.Output;

namespace Sholto.App.Audio.Native.Tests;

internal sealed class NoControllerCard : IControllerSoundCard
{
    public bool Matches(string? nodeOrDesc) => false;
}
