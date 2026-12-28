namespace Sholto.App.Audio.Native;

/// <summary>Raises the priority of the engine's sound thread, which the engine only names by its id.</summary>
internal interface INativeThreadPromoter
{
    void Promote(int threadId);
}
