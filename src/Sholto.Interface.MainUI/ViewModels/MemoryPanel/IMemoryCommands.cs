using Sholto.Data.Cues;
using Sholto.Data.Loops;

namespace Sholto.Interface.MainUI.ViewModels.MemoryPanel;

/// <summary>The memory panel's and the waveform's actions on one deck's memory points: each sends exactly one
/// command, with the MainUI origin naming what on screen was used (<paramref name="gesture"/>).</summary>
public interface IMemoryCommands
{
    /// <summary>Call a memory point: a memory cue seeks there, a saved loop seeks to its start and engages.</summary>
    void Call(int id, string gesture);

    /// <summary>Change a memory point (move, rename, recolour, make active); the App matches it by id.</summary>
    void Update(MemoryPoint point, string gesture);

    void Delete(int id, string gesture);

    /// <summary>Move one edge of the running loop (a handle dragged on the waveform).</summary>
    void MoveLoopEdge(LoopEdge edge, double sec, string gesture);
}
