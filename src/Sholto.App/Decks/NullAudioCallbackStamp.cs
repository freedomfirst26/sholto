using Sholto.App.Audio.Timing;


namespace Sholto.App.Decks;

public sealed class NullAudioCallbackStamp : IAudioCallbackStamp
{
    public long Sequence => 0;

    public long Ticks => 0;

    public void Begin() { }

    public void End(long ticks) { }
}
