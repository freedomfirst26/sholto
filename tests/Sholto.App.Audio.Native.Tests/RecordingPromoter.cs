using Sholto.App.Audio.Native;

namespace Sholto.App.Audio.Native.Tests;

internal sealed class RecordingPromoter : INativeThreadPromoter
{
    public List<int> Promoted { get; } = [];

    public void Promote(int threadId) => Promoted.Add(threadId);
}
