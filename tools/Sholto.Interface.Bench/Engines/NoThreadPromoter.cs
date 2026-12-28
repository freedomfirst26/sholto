using Sholto.App.Audio.Native;

namespace Sholto.Interface.Bench.Engines;

/// <summary>Bench raises no thread's priority.</summary>
internal sealed class NoThreadPromoter : INativeThreadPromoter
{
    public void Promote(int threadId)
    {
    }
}
