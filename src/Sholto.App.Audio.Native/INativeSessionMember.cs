namespace Sholto.App.Audio.Native;

/// <summary>Something whose wishes an engine holds: it can tell a new engine all of them again. Both are called under
/// the session's gate.</summary>
internal interface INativeSessionMember
{
    /// <summary>The engine is about to be destroyed: remember what only it knows.</summary>
    void Capture();

    /// <summary>A new engine exists and has been told nothing.</summary>
    void Replay();
}
